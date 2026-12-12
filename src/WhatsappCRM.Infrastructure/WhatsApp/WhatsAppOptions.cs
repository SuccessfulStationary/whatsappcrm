namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed class WhatsAppOptions
{
    public const string SectionName = "WhatsApp";

    public string GraphApiBaseUrl { get; set; } = "https://graph.facebook.com";

    public string MetaAppSecret { get; set; } = string.Empty;

    public WhatsAppKeyVaultOptions KeyVault { get; set; } = new();

    // ConfigurationBinder supports string and enum dictionary keys, not Guid keys.
    // Keep the configuration keys as strings and parse tenant IDs at lookup time.
    public Dictionary<string, WhatsAppTenantOptions> Tenants { get; set; } = new();
}

public sealed class WhatsAppKeyVaultOptions
{
    public string? VaultUri { get; set; }
}

public sealed class WhatsAppTenantOptions
{
    public string PhoneNumberId { get; set; } = string.Empty;

    public string WabaId { get; set; } = string.Empty;

    public string PermanentAccessToken { get; set; } = string.Empty;

    public string WebhookVerifyToken { get; set; } = string.Empty;

    public string GraphApiVersion { get; set; } = string.Empty;
}

public sealed record WhatsAppTenantConfig(
    Guid TenantId,
    string PhoneNumberId,
    string WabaId,
    string PermanentAccessToken,
    string WebhookVerifyToken,
    string GraphApiVersion);
