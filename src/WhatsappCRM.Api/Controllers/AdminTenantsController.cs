using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Api.Admin;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/admin/tenants")]
public sealed class AdminTenantsController(
    IAdminTenantOnboardingService onboardingService,
    ILogger<AdminTenantsController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTenant(
        [FromBody] CreateAdminTenantRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await onboardingService
                .CreateTenantAsync(request, cancellationToken)
                .ConfigureAwait(false);

            return Created(
                $"/api/tenants/{result.TenantId}/whatsapp/phone-number/status",
                result);
        }
        catch (DuplicateAdminTenantException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (AdminTenantKeyVaultNotConfiguredException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = exception.Message });
        }
        catch (AdminTenantSecretStoreException exception)
        {
            logger.LogError(exception.InnerFailure ?? exception, "Failed to store tenant onboarding secrets.");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "Rejected admin tenant onboarding request.");
            return BadRequest(new { error = exception.Message });
        }
    }
}
