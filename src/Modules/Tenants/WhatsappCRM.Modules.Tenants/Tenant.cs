namespace WhatsappCRM.Modules.Tenants;

public sealed class Tenant
{
    public Guid Id { get; set; }

    public string WabaId { get; set; } = string.Empty;

    public string PhoneNumberId { get; set; } = string.Empty;

    public string AccessTokenReference { get; set; } = string.Empty;

    public MessagingTier MessagingTier { get; set; } = MessagingTier.Unknown;

    public string? MessagingLimitTierRaw { get; set; }

    public PhoneNumberQualityRating PhoneNumberQualityRating { get; set; } = PhoneNumberQualityRating.Unknown;

    public string? PhoneNumberQualityRatingRaw { get; set; }

    public DateTimeOffset? PhoneNumberStatusLastSyncedAt { get; set; }

    public string? PhoneNumberStatusLastSyncError { get; set; }
}
