using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Modules.Broadcasting.Contacts;

public sealed class Contact : ITenantScoped
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Phone { get; set; } = string.Empty;

    public OptInStatus OptInStatus { get; set; } = OptInStatus.Unknown;

    public DateTimeOffset? OptInTimestamp { get; set; }

    public DateTimeOffset? OptOutTimestamp { get; set; }

    public string? Source { get; set; }

    public string? OptOutSource { get; set; }

    public string TagsJson { get; set; } = "[]";

    public DateTimeOffset? LastInboundAt { get; set; }
}
