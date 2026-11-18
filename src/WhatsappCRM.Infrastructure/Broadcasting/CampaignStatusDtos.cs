using WhatsappCRM.Modules.Broadcasting.Campaigns;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed record CampaignStatusCounts(
    int Total,
    int Pending,
    int Sent,
    int Delivered,
    int Read,
    int Failed);

public sealed record CampaignStatusResult(
    Guid TenantId,
    Guid CampaignId,
    CampaignStatus CampaignStatus,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    int TargetRecipientCount,
    string? FailureReason,
    CampaignStatusCounts Counts);

public sealed record CampaignRecipientStatusNotification(
    Guid TenantId,
    Guid CampaignId,
    Guid CampaignRecipientId,
    Guid ContactId,
    string? MetaMessageId,
    CampaignRecipientStatus Status,
    DateTimeOffset EventAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? DeliveredAt,
    DateTimeOffset? ReadAt,
    DateTimeOffset? FailedAt,
    CampaignStatusResult Aggregate);
