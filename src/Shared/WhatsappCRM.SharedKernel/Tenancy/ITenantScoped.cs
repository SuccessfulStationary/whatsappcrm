namespace WhatsappCRM.SharedKernel.Tenancy;

public interface ITenantScoped
{
    Guid TenantId { get; set; }
}
