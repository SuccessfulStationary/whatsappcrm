using Azure.Core;
using Azure.Identity;

namespace WhatsappCRM.Api.Admin;

public static class AdminTenantOnboardingServiceCollectionExtensions
{
    public static IServiceCollection AddAdminTenantOnboarding(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<AdminTenantOnboardingOptions>()
            .Bind(configuration.GetSection(AdminTenantOnboardingOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.KeyVaultSecretPrefix),
                $"{AdminTenantOnboardingOptions.SectionName}:KeyVaultSecretPrefix is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.DefaultGraphApiVersion),
                $"{AdminTenantOnboardingOptions.SectionName}:DefaultGraphApiVersion is required.")
            .Validate(
                options => options.KeyVaultConfigurationReloadMinutes > 0,
                $"{AdminTenantOnboardingOptions.SectionName}:KeyVaultConfigurationReloadMinutes must be greater than zero.");

        services.AddSingleton<TokenCredential, DefaultAzureCredential>();
        services.AddScoped<IAdminTenantOnboardingService, AdminTenantOnboardingService>();

        return services;
    }
}
