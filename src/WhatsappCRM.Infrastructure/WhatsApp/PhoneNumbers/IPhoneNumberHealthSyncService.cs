namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

public interface IPhoneNumberHealthSyncService
{
    Task SyncAllTenantsAsync();

    Task<TenantPhoneNumberHealthSyncResult> SyncTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);
}
