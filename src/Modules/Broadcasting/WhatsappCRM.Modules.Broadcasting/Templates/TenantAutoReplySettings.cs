using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.Templates;

public sealed class TenantAutoReplySettings : ITenantScoped
{
    public Guid TenantId { get; set; }

    public bool Enabled { get; set; }

    public string WelcomeReplyText { get; set; } = string.Empty;

    public string QuoteKeyword { get; set; } = "QUOTE";

    public string QuoteReplyText { get; set; } = string.Empty;
}
