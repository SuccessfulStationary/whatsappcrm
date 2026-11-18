namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface IContactMessagingEligibilityService
{
    Task EnsureCanSendToContactAsync(
        Guid tenantId,
        string toPhone,
        CancellationToken cancellationToken = default);
}
