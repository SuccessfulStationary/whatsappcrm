using Microsoft.Extensions.Options;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed class WhatsAppTenantConfigResolver(
    IOptionsMonitor<WhatsAppOptions> options,
    ITenantContext tenantContext) : IWhatsAppTenantConfigResolver
{
    public WhatsAppTenantConfig GetCurrentTenantConfig()
    {
        if (tenantContext.TenantId == Guid.Empty)
        {
            throw new InvalidOperationException("A valid X-Tenant-Id header is required to resolve WhatsApp tenant configuration.");
        }

        return GetTenantConfig(tenantContext.TenantId);
    }

    public WhatsAppTenantConfig GetTenantConfig(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        var currentOptions = options.CurrentValue;
        WhatsAppTenantOptions? tenantOptions = null;
        foreach (var configuredTenant in currentOptions.Tenants)
        {
            if (Guid.TryParse(configuredTenant.Key, out var configuredTenantId) && configuredTenantId == tenantId)
            {
                tenantOptions = configuredTenant.Value;
                break;
            }
        }

        if (tenantOptions is null)
        {
            throw BuildValidationException(
                $"WhatsApp configuration is missing for tenant '{tenantId}'. Expected section '{WhatsAppOptions.SectionName}:Tenants:{tenantId}'.");
        }

        var missing = new List<string>();
        var phoneNumberId = Required(tenantId, nameof(WhatsAppTenantOptions.PhoneNumberId), tenantOptions.PhoneNumberId, missing);
        var wabaId = Required(tenantId, nameof(WhatsAppTenantOptions.WabaId), tenantOptions.WabaId, missing);
        var permanentAccessToken = Required(tenantId, nameof(WhatsAppTenantOptions.PermanentAccessToken), tenantOptions.PermanentAccessToken, missing);
        var webhookVerifyToken = Required(tenantId, nameof(WhatsAppTenantOptions.WebhookVerifyToken), tenantOptions.WebhookVerifyToken, missing);
        var graphApiVersion = Required(tenantId, nameof(WhatsAppTenantOptions.GraphApiVersion), tenantOptions.GraphApiVersion, missing);

        if (missing.Count > 0)
        {
            throw BuildValidationException($"Missing WhatsApp tenant configuration values: {string.Join(", ", missing)}.");
        }

        try
        {
            graphApiVersion = WhatsAppGraphEndpoint.NormalizeGraphApiVersion(graphApiVersion);
        }
        catch (InvalidOperationException exception)
        {
            throw BuildValidationException(exception.Message);
        }

        return new WhatsAppTenantConfig(
            tenantId,
            phoneNumberId,
            wabaId,
            permanentAccessToken,
            webhookVerifyToken,
            graphApiVersion);
    }

    private static string Required(Guid tenantId, string key, string? value, ICollection<string> missing)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            missing.Add($"{WhatsAppOptions.SectionName}:Tenants:{tenantId}:{key}");
            return string.Empty;
        }

        return value.Trim();
    }

    private static OptionsValidationException BuildValidationException(string failure) =>
        new(WhatsAppOptions.SectionName, typeof(WhatsAppOptions), [failure]);
}
