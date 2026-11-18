using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/campaigns")]
public sealed class TenantCampaignsController(
    ICampaignStatusQueryService campaignStatusQueryService,
    ILogger<TenantCampaignsController> logger) : ControllerBase
{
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
}
