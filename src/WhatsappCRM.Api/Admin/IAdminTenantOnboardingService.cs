namespace WhatsappCRM.Api.Admin;

public interface IAdminTenantOnboardingService
{
    Task<AdminTenantCreatedResult> CreateTenantAsync(
        CreateAdminTenantRequest request,
        CancellationToken cancellationToken = default);
}
