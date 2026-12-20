using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.Modules.Tenants;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/campaigns")]
public sealed class TenantCampaignsController(
    ICampaignStatusQueryService campaignStatusQueryService,
    TenantMessageTemplateService templateService,
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    IBroadcastCampaignJobScheduler jobScheduler,
    ILogger<TenantCampaignsController> logger) : ControllerBase
{
    [HttpGet("templates")]
    public async Task<IActionResult> GetTemplates(Guid tenantId, CancellationToken cancellationToken)
    {
        try { return Ok(await templateService.SyncAsync(tenantId, cancellationToken).ConfigureAwait(false)); }
        catch (UnknownTenantException exception) { return NotFound(new { error = exception.Message }); }
        catch (InvalidOperationException exception) { return BadRequest(new { error = exception.Message }); }
        catch (ArgumentException exception) { return BadRequest(new { error = exception.Message }); }
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid tenantId, CancellationToken cancellationToken)
    {
        tenantContext.SetTenantId(tenantId);
        var rows = await dbContext.Campaigns.AsNoTracking()
            .OrderByDescending(c => c.StartedAt ?? c.ScheduledTime)
            .Take(50)
            .Select(c => new { c.Id, Status = c.Status.ToString(), TemplateName = c.TemplateNameSnapshot, c.TargetRecipientCount, c.SentCount, c.FailedCount, c.StartedAt, c.CompletedAt, c.FailureReason,
                AcceptedCount = dbContext.CampaignRecipients.Count(r => r.CampaignId == c.Id && r.MetaMessageId != null),
                DeliveredCount = dbContext.CampaignRecipients.Count(r => r.CampaignId == c.Id && (r.Status == CampaignRecipientStatus.Delivered || r.Status == CampaignRecipientStatus.Read)),
                ReadCount = dbContext.CampaignRecipients.Count(r => r.CampaignId == c.Id && r.Status == CampaignRecipientStatus.Read),
                DeliveryFailedCount = dbContext.CampaignRecipients.Count(r => r.CampaignId == c.Id && r.Status == CampaignRecipientStatus.Failed) })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(rows);
    }

    [HttpGet("{id:guid}/recipients")]
    public async Task<IActionResult> Recipients(Guid tenantId, Guid id, [FromQuery] int skip = 0, [FromQuery] int take = 100, CancellationToken cancellationToken = default)
    {
        tenantContext.SetTenantId(tenantId);
        if (!await dbContext.Campaigns.AsNoTracking().AnyAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false))
            return NotFound(new { error = "Campaign not found." });
        skip = Math.Max(0, skip);
        take = Math.Clamp(take, 1, 100);
        var query = dbContext.CampaignRecipients.AsNoTracking().Where(r => r.CampaignId == id);
        var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await query.OrderBy(r => r.Contact.Phone).ThenBy(r => r.Id).Skip(skip).Take(take)
            .Select(r => new { r.Id, Phone = r.Contact.Phone, Status = r.Status.ToString(), r.SentAt, r.DeliveredAt, r.ReadAt, r.FailedAt, r.ErrorCode, r.ErrorTitle, r.ErrorDetails, r.AutoRetryEnabled, r.RetryCount, r.RetryState, r.NextRetryAt, r.RetryStopReason })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(new { total, skip, take, items });
    }

    [HttpGet("preview")]
    public async Task<IActionResult> Preview(Guid tenantId, [FromQuery] string? source, CancellationToken cancellationToken)
    {
        tenantContext.SetTenantId(tenantId);
        var tenant = await dbContext.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.Id == tenantId, cancellationToken).ConfigureAwait(false);
        if (tenant is null) return NotFound(new { error = "Tenant not found." });
        var query = dbContext.Contacts.AsNoTracking().Where(c => c.OptInStatus == OptInStatus.OptedIn);
        if (!string.IsNullOrWhiteSpace(source)) query = query.Where(c => c.Source == source.Trim());
        var count = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var limit = MessagingTierCapabilities.GetDashboardRecipientLimit(tenant.MessagingTier);
        return Ok(new { recipientCount = count, recipientLimit = limit, withinLimit = limit is null || count <= limit.Value });
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid tenantId, [FromBody] CreateCampaignRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TemplateId)) return BadRequest(new { error = "Choose a synced WhatsApp template." });
        tenantContext.SetTenantId(tenantId);
        var template = await dbContext.MessageTemplates.SingleOrDefaultAsync(t => t.MetaTemplateId == request.TemplateId, cancellationToken).ConfigureAwait(false);
        if (template is null) return BadRequest(new { error = "Refresh WhatsApp templates and choose an available template." });
        if (!string.Equals(template.ApprovalStatus, "APPROVED", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Only Meta-approved templates can be used for a broadcast." });
        if (template.Category != MessageTemplateCategory.Marketing)
            return BadRequest(new { error = "Broadcasts require a Meta marketing template." });
        if (!ValidJsonArray(request.TemplateComponentsJson)) return BadRequest(new { error = "Template parameters must be a JSON array." });
        if (!string.IsNullOrWhiteSpace(request.SegmentFilterJson) && !ValidJsonObject(request.SegmentFilterJson))
            return BadRequest(new { error = "Recipient filters must be a JSON object." });

        var campaign = new Campaign
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MessageTemplateId = template.Id,
            Status = CampaignStatus.Draft,
            SegmentFilterJson = request.SegmentFilterJson,
            TemplateComponentsJson = request.TemplateComponentsJson,
            MetaTemplateIdSnapshot = template.MetaTemplateId,
            TemplateNameSnapshot = template.MetaTemplateName,
            TemplateLanguageSnapshot = template.LanguageCode,
            TemplateDefinitionSnapshotJson = template.ComponentsJson
        };
        dbContext.Campaigns.Add(campaign);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return CreatedAtAction(nameof(GetStatus), new { tenantId, id = campaign.Id }, new { campaignId = campaign.Id, campaign.Status, template.MetaTemplateName });
    }

    [HttpPost("{id:guid}/launch")]
    public async Task<IActionResult> Launch(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var templates = await templateService.SyncAsync(tenantId, cancellationToken).ConfigureAwait(false);
            tenantContext.SetTenantId(tenantId);
            var campaign = await dbContext.Campaigns.Include(c => c.MessageTemplate).SingleOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
            if (campaign is null) return NotFound(new { error = "Campaign not found." });
            if (campaign.Status is not CampaignStatus.Draft and not CampaignStatus.Failed) return Conflict(new { error = "Only draft or failed campaigns can be launched." });
            var approved = templates.Any(t => t.Id == campaign.MetaTemplateIdSnapshot && string.Equals(t.Status, "APPROVED", StringComparison.OrdinalIgnoreCase));
            if (!approved) return BadRequest(new { error = "The selected template is no longer approved in Meta." });
            if (campaign.MessageTemplate.Category != MessageTemplateCategory.Marketing)
                return BadRequest(new { error = "The selected template is no longer categorized as marketing." });
            if (!string.Equals(campaign.TemplateDefinitionSnapshotJson, campaign.MessageTemplate.ComponentsJson, StringComparison.Ordinal))
                return BadRequest(new { error = "This template changed after the campaign was drafted. Create a new campaign using the latest approved version." });
            campaign.Status = CampaignStatus.Scheduled;
            campaign.ScheduledTime = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            var jobId = jobScheduler.EnqueueRunCampaign(id);
            return Accepted(new { campaignId = id, jobId, status = campaign.Status.ToString() });
        }
        catch (UnknownTenantException exception) { return NotFound(new { error = exception.Message }); }
        catch (InvalidOperationException exception) { return BadRequest(new { error = exception.Message }); }
    }

    [HttpGet("{id:guid}/status")]
    public async Task<IActionResult> GetStatus(
        Guid tenantId,
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var status = await campaignStatusQueryService
                .GetStatusAsync(tenantId, id, cancellationToken)
                .ConfigureAwait(false);

            return Ok(status);
        }
        catch (UnknownTenantException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (CampaignNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(
                exception,
                "Rejected campaign status request for tenant {TenantId}, campaign {CampaignId}.",
                tenantId,
                id);
            return BadRequest(new { error = exception.Message });
        }
    }

    private static bool ValidJsonArray(string? json)
    {
        try { using var document = System.Text.Json.JsonDocument.Parse(json ?? "[]"); return document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array; }
        catch (System.Text.Json.JsonException) { return false; }
    }

    private static bool ValidJsonObject(string json)
    {
        try { using var document = System.Text.Json.JsonDocument.Parse(json); return document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object; }
        catch (System.Text.Json.JsonException) { return false; }
    }
}

public sealed record CreateCampaignRequest(string TemplateId, string? SegmentFilterJson, string TemplateComponentsJson = "[]");
