using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Api.Tenancy;

public sealed class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : IWritableTenantContext
{
    private const string TenantHeaderName = "X-Tenant-Id";
    private Guid? _tenantId;

    public Guid TenantId
    {
        get
        {
            if (_tenantId.HasValue)
            {
                return _tenantId.Value;
            }

            var rawTenantId = httpContextAccessor.HttpContext?.Request.Headers[TenantHeaderName].FirstOrDefault();
            return Guid.TryParse(rawTenantId, out var tenantId) ? tenantId : Guid.Empty;
        }
    }

    public void SetTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        _tenantId = tenantId;
    }
}
