using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.InboundMessages;

public sealed class OutboundInboxMessage : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid ContactId { get; set; }

    public string? MetaMessageId { get; set; }

    public string TextBody { get; set; } = string.Empty;

    public DateTimeOffset SentAt { get; set; }
}
