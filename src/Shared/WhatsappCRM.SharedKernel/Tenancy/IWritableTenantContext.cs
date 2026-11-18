namespace WhatsappCRM.SharedKernel.Tenancy;

public interface IWritableTenantContext : ITenantContext
{
    void SetTenantId(Guid tenantId);
}
