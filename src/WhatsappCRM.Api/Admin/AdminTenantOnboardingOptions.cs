namespace WhatsappCRM.Api.Admin;

public sealed class AdminTenantOnboardingOptions
{
    public const string SectionName = "AdminTenantOnboarding";

    public string KeyVaultSecretPrefix { get; set; } = "WhatsApp";

    public string DefaultGraphApiVersion { get; set; } = "25.0";

    public int KeyVaultConfigurationReloadMinutes { get; set; } = 5;
}
