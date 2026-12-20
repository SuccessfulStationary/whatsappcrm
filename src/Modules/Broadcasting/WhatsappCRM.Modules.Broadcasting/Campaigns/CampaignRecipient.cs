using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.Campaigns;

public sealed class CampaignRecipient : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid CampaignId { get; set; }

    public Campaign Campaign { get; set; } = null!;

    public Guid ContactId { get; set; }

    public Contact Contact { get; set; } = null!;

    public string? MetaMessageId { get; set; }

    public CampaignRecipientStatus Status { get; set; } = CampaignRecipientStatus.Pending;

    public DateTimeOffset? SentAt { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }

    public DateTimeOffset? ReadAt { get; set; }

    public DateTimeOffset? FailedAt { get; set; }

    public DateTimeOffset? LastStatusEventAt { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorTitle { get; set; }

    public string? ErrorDetails { get; set; }

    public bool AutoRetryEnabled { get; set; }
    public int RetryCount { get; set; }
    public string RetryState { get; set; } = "None";
    public DateTimeOffset? NextRetryAt { get; set; }
    public DateTimeOffset? RetryClaimedAt { get; set; }
    public string? RetryStopReason { get; set; }
}
