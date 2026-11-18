namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface IContactConsentService
{
    Task<ContactConsentResult> RecordOptInAsync(
        Guid tenantId,
        string phone,
        DateTimeOffset timestamp,
        string source,
        CancellationToken cancellationToken = default);

    Task<ContactConsentResult> RecordOptOutAsync(
        Guid tenantId,
        string phone,
        DateTimeOffset? timestamp = null,
        string? source = null,
        CancellationToken cancellationToken = default);
}
