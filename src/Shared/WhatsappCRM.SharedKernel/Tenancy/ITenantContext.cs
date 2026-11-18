namespace WhatsappCRM.SharedKernel.Tenancy;

public interface ITenantContext
{
    Guid TenantId { get; }
}
