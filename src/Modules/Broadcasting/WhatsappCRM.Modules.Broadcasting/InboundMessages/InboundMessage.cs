using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.InboundMessages;

public sealed class InboundMessage : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid ContactId { get; set; }

    public Contact Contact { get; set; } = null!;

    public string MetaMessageId { get; set; } = string.Empty;

    public string FromPhone { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string? TextBody { get; set; }

    public string PayloadJson { get; set; } = "{}";

    public DateTimeOffset ReceivedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}
