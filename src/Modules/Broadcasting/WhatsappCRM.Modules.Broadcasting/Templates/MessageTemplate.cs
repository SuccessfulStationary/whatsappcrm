using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.Templates;

public sealed class MessageTemplate : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string MetaTemplateName { get; set; } = string.Empty;

    public string LanguageCode { get; set; } = string.Empty;

    public MessageTemplateCategory Category { get; set; } = MessageTemplateCategory.Utility;

    public string VariableSchemaJson { get; set; } = "{}";

    public string MetaTemplateId { get; set; } = string.Empty;

    public string ApprovalStatus { get; set; } = "UNKNOWN";

    public string ComponentsJson { get; set; } = "[]";
}
