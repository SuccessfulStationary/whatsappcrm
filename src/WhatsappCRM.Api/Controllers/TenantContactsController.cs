using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.Persistence;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/contacts")]
public sealed class TenantContactsController(
    IContactConsentService contactConsentService,
    WhatsappCrmDbContext dbContext,
    ILogger<TenantContactsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListContacts(
        Guid tenantId,
        [FromQuery] string? search,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
        {
            return BadRequest(new { error = "A valid tenant ID is required." });
        }

        take = Math.Clamp(take, 1, 250);
        var query = dbContext.Contacts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(contact => contact.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(contact => contact.Phone.Contains(term));
        }

        var contacts = await query
            .OrderByDescending(contact => contact.LastInboundAt)
            .ThenBy(contact => contact.Phone)
            .Take(take)
            .Select(contact => new TenantContactListItem(
                contact.Id,
                contact.Phone,
                contact.OptInStatus.ToString(),
                contact.OptInTimestamp,
                contact.OptOutTimestamp,
                contact.Source,
                contact.OptOutSource,
                contact.TagsJson,
                contact.LastInboundAt))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Ok(contacts.Select(contact => contact with { Tags = ParseTags(contact.TagsJson) }));
    }

    [HttpPost("opt-in")]
    public async Task<IActionResult> OptIn(
        Guid tenantId,
        [FromBody] OptInContactRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await contactConsentService
                .RecordOptInAsync(
                    tenantId,
                    request.Phone!,
                    request.Timestamp!.Value,
                    request.Source!,
                    cancellationToken)
                .ConfigureAwait(false);

            return Ok(result);
        }
        catch (InvalidContactPhoneNumberException exception)
        {
            return ValidationProblem(nameof(request.Phone), exception.Message);
        }
        catch (DuplicateContactPhoneNumberException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (UnknownTenantException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "Rejected contact opt-in request for tenant {TenantId}.", tenantId);
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpPost("opt-out")]
    public async Task<IActionResult> OptOut(
        Guid tenantId,
        [FromBody] OptOutContactRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await contactConsentService
                .RecordOptOutAsync(
                    tenantId,
                    request.Phone!,
                    request.Timestamp,
                    request.Source,
                    cancellationToken)
                .ConfigureAwait(false);

            return Ok(result);
        }
        catch (InvalidContactPhoneNumberException exception)
        {
            return ValidationProblem(nameof(request.Phone), exception.Message);
        }
        catch (UnknownTenantException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "Rejected contact opt-out request for tenant {TenantId}.", tenantId);
            return BadRequest(new { error = exception.Message });
        }
    }

    private ActionResult ValidationProblem(string key, string error)
    {
        ModelState.AddModelError(key, error);
        return ValidationProblem(ModelState);
    }

    private static IReadOnlyCollection<string> ParseTags(string tagsJson)
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(tagsJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}

public sealed record TenantContactListItem(
    Guid ContactId,
    string Phone,
    string OptInStatus,
    DateTimeOffset? OptInTimestamp,
    DateTimeOffset? OptOutTimestamp,
    string? Source,
    string? OptOutSource,
    string TagsJson,
    DateTimeOffset? LastInboundAt)
{
    public IReadOnlyCollection<string> Tags { get; init; } = [];
}

public sealed class OptInContactRequest
{
    [Required]
    public string? Phone { get; set; }

    [Required]
    public DateTimeOffset? Timestamp { get; set; }

    [Required]
    [MaxLength(128)]
    public string? Source { get; set; }
}

public sealed class OptOutContactRequest
{
    [Required]
    public string? Phone { get; set; }

    public DateTimeOffset? Timestamp { get; set; }

    [MaxLength(128)]
    public string? Source { get; set; }
}
