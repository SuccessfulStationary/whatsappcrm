namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

public sealed record TenantPhoneNumberHealthResult(
    Guid TenantId,
    string PhoneNumberId,
    string QualityRating,
    string? QualityRatingRaw,
    string MessagingTier,
    string? MessagingLimitTierRaw,
    int? MessagingTierCapacity,
    bool IsMessagingTierUnlimited,
    DateTimeOffset? LastSyncedAt,
    bool IsStale,
    string? LastSyncError,
    int? RecipientCount,
    bool? WouldExceedCurrentTier,
    string? Warning);

public sealed record TenantPhoneNumberHealthSyncResult(
    Guid TenantId,
    bool Succeeded,
    string? QualityRatingRaw,
    string? MessagingLimitTierRaw,
    string? Error);
