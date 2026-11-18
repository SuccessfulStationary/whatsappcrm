using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Persistence;

internal sealed class DesignTimeTenantContext : ITenantContext
{
    public Guid TenantId => Guid.Empty;
}
