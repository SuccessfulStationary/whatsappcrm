namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed record ContactConsentResult(
    Guid TenantId,
    Guid ContactId,
    string Phone,
    string OptInStatus,
    DateTimeOffset? OptInTimestamp,
    DateTimeOffset? OptOutTimestamp,
    string? Source,
    string? OptOutSource);
