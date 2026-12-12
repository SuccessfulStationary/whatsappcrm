using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.Campaigns;

public sealed class Campaign : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid MessageTemplateId { get; set; }

    public MessageTemplate MessageTemplate { get; set; } = null!;

    public DateTimeOffset? ScheduledTime { get; set; }

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;

    public string? SegmentFilterJson { get; set; }

    public string TemplateComponentsJson { get; set; } = "[]";

    public string MetaTemplateIdSnapshot { get; set; } = string.Empty;

    public string TemplateNameSnapshot { get; set; } = string.Empty;

    public string TemplateLanguageSnapshot { get; set; } = string.Empty;

    public string TemplateDefinitionSnapshotJson { get; set; } = "[]";

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public int TargetRecipientCount { get; set; }

    public int SentCount { get; set; }

    public int FailedCount { get; set; }

    public string? FailureReason { get; set; }

    public ICollection<CampaignRecipient> Recipients { get; } = new HashSet<CampaignRecipient>();
}
