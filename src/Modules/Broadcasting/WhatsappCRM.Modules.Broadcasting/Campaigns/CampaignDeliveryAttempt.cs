using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.Campaigns;

public sealed class CampaignDeliveryAttempt : ITenantScoped
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CampaignRecipientId { get; set; }
    public int AttemptNumber { get; set; }
    public string Status { get; set; } = "Sending";
    public string? MetaMessageId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorTitle { get; set; }
    public string? ErrorDetails { get; set; }
}
