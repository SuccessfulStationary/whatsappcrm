using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Api.Admin;
using WhatsappCRM.Infrastructure.Persistence;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/admin/tenants")]
public sealed class AdminTenantsController(
    IAdminTenantOnboardingService onboardingService,
    WhatsappCrmDbContext dbContext,
    ILogger<AdminTenantsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListTenants(CancellationToken cancellationToken)
    {
        var tenants = await dbContext.Tenants
            .AsNoTracking()
            .OrderBy(tenant => tenant.PhoneNumberId)
            .Select(tenant => new AdminTenantListItem(
                tenant.Id,
                tenant.WabaId,
                tenant.PhoneNumberId,
                tenant.MessagingTier.ToString(),
                tenant.PhoneNumberQualityRating.ToString(),
                tenant.PhoneNumberStatusLastSyncedAt))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Ok(tenants);
    }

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
    [HttpPost]
    public async Task<IActionResult> TestEndpoint(
        [FromBody] CreateAdminTenantRequest request,
        CancellationToken cancellationToken)
    {
        return null;
    }
}

public sealed record AdminTenantListItem(
    Guid TenantId,
    string WabaId,
    string PhoneNumberId,
    string MessagingTier,
    string PhoneNumberQualityRating,
    DateTimeOffset? PhoneNumberStatusLastSyncedAt);
