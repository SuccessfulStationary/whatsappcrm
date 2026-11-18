using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/contacts")]
public sealed class TenantContactsController(
    IContactConsentService contactConsentService,
    ILogger<TenantContactsController> logger) : ControllerBase
{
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
