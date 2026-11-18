using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/whatsapp/phone-number")]
public sealed class TenantPhoneNumberController(
    IPhoneNumberHealthQueryService phoneNumberHealthQueryService,
    ILogger<TenantPhoneNumberController> logger) : ControllerBase
{
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(
        Guid tenantId,
        [FromQuery] int? recipientCount,
        CancellationToken cancellationToken)
    {
        try
        {
            var status = await phoneNumberHealthQueryService
                .GetTenantHealthAsync(tenantId, recipientCount, cancellationToken)
                .ConfigureAwait(false);

            return Ok(status);
        }
        catch (UnknownTenantException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "Rejected phone number status request for tenant {TenantId}.", tenantId);
            return BadRequest(new { error = exception.Message });
        }
    }
}
