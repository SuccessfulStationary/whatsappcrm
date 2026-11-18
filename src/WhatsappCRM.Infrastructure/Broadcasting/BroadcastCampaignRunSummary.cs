namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed record BroadcastCampaignRunSummary(
    Guid CampaignId,
    Guid TenantId,
    int TargetRecipientCount,
    int SentCount,
    int FailedCount,
    string? FailureReason);
