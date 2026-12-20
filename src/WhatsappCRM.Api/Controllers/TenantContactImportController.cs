using System.IO.Compression;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/contacts/import")]
public sealed class TenantContactImportController(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext) : ControllerBase
{
    private const long MaxFileBytes = 2 * 1024 * 1024;
    private const long MaxExpandedBytes = 20 * 1024 * 1024;
    private const int MaxRows = 5000;
    private const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("template")]
    public IActionResult Template(Guid tenantId)
    {
        if (tenantId == Guid.Empty) return BadRequest(new { error = "A valid workspace is required." });
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Contacts");
        sheet.Cell(1, 1).Value = "Phone";
        sheet.Cell(1, 2).Value = "Consent Source";
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Column(1).Width = 25;
        sheet.Column(1).Style.NumberFormat.Format = "@";
        sheet.Column(2).Width = 35;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), ContentType, "contacts-import-template.xlsx");
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileBytes + 65536)]
    public async Task<IActionResult> Import(Guid tenantId, [FromForm] IFormFile? file, [FromForm] bool consentConfirmed, CancellationToken cancellationToken)
    {
        if (!consentConfirmed) return BadRequest(new { error = "Confirm that all listed contacts agreed to WhatsApp marketing messages." });
        if (tenantId == Guid.Empty) return BadRequest(new { error = "A valid workspace is required." });
        if (file is null || file.Length == 0 || file.Length > MaxFileBytes || !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Choose an .xlsx file no larger than 2 MB." });
        tenantContext.SetTenantId(tenantId);
        if (!await dbContext.Tenants.AsNoTracking().AnyAsync(t => t.Id == tenantId, cancellationToken))
            return NotFound(new { error = "Workspace not found." });

        using var data = new MemoryStream();
        await file.CopyToAsync(data, cancellationToken);
        data.Position = 0;
        try
        {
            using var zip = new ZipArchive(data, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count > 200 || zip.Entries.Sum(e => e.Length) > MaxExpandedBytes)
                return BadRequest(new { error = "The workbook is too large or complex." });
        }
        catch (InvalidDataException) { return BadRequest(new { error = "The file is not a valid Excel workbook." }); }
        data.Position = 0;

        List<ImportCandidate> candidates = [];
        List<ImportIssue> issues = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        try
        {
            using var workbook = new XLWorkbook(data);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet is null || !string.Equals(sheet.Cell(1, 1).GetString().Trim(), "Phone", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(sheet.Cell(1, 2).GetString().Trim(), "Consent Source", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { error = "Use the template with Phone and Consent Source in the first two columns." });
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            if (lastRow > MaxRows + 1) return BadRequest(new { error = $"The file must contain no more than {MaxRows} data rows." });
            for (var row = 2; row <= lastRow; row++)
            {
                var phoneCell = sheet.Cell(row, 1);
                var sourceCell = sheet.Cell(row, 2);
                if (phoneCell.IsEmpty() && sourceCell.IsEmpty()) continue;
                if (phoneCell.HasFormula || sourceCell.HasFormula)
                {
                    issues.Add(new(row, "Invalid", "Formulas are not supported. Enter values as text."));
                    continue;
                }
                var source = sourceCell.GetString().Trim();
                if (source.Length is 0 or > 128)
                {
                    issues.Add(new(row, "Invalid", "Consent Source is required and must be 128 characters or fewer."));
                    continue;
                }
                string phone;
                try { phone = ContactPhoneNumber.Normalize(phoneCell.GetString()); }
                catch (InvalidContactPhoneNumberException ex) { issues.Add(new(row, "Invalid", ex.Message)); continue; }
                if (!seen.Add(phone)) { issues.Add(new(row, "Duplicate", "Duplicate phone number in this file.")); continue; }
                candidates.Add(new(row, phone, source));
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException or FormatException or System.Xml.XmlException or NotSupportedException)
        { return BadRequest(new { error = "The file could not be read as an Excel workbook. Download a new template and try again." }); }

        var imported = 0;
        foreach (var candidate in candidates)
        {
            if (await dbContext.Contacts.AsNoTracking().AnyAsync(c => c.Phone == candidate.Phone, cancellationToken))
            {
                issues.Add(new(candidate.Row, "Duplicate", "Contact already exists in this workspace; its status was not changed."));
                continue;
            }
            var contact = new Contact { Id = Guid.NewGuid(), TenantId = tenantId, Phone = candidate.Phone, Source = candidate.Source,
                OptInStatus = OptInStatus.OptedIn, OptInTimestamp = DateTimeOffset.UtcNow, TagsJson = "[]" };
            dbContext.Contacts.Add(contact);
            try { await dbContext.SaveChangesAsync(cancellationToken); imported++; }
            catch (DbUpdateException)
            {
                dbContext.Entry(contact).State = EntityState.Detached;
                if (!await dbContext.Contacts.AsNoTracking().AnyAsync(c => c.Phone == candidate.Phone, cancellationToken)) throw;
                issues.Add(new(candidate.Row, "Duplicate", "Contact already exists in this workspace; its status was not changed."));
            }
            dbContext.Entry(contact).State = EntityState.Detached;
        }
        return Ok(new ContactImportResult(imported, issues.Count(i => i.Kind == "Duplicate"), issues.Count(i => i.Kind == "Invalid"), issues.OrderBy(i => i.Row).ToArray()));
    }

    private sealed record ImportCandidate(int Row, string Phone, string Source);
    public sealed record ImportIssue(int Row, string Kind, string Reason);
    public sealed record ContactImportResult(int Added, int Duplicates, int Invalid, IReadOnlyList<ImportIssue> Issues);
}
