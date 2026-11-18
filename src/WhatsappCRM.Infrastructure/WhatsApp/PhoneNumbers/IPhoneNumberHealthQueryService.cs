namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

public interface IPhoneNumberHealthQueryService
{
    Task<TenantPhoneNumberHealthResult> GetTenantHealthAsync(
        Guid tenantId,
        int? recipientCount = null,
        CancellationToken cancellationToken = default);
}
