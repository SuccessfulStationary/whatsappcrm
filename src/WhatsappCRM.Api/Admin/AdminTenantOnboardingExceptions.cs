namespace WhatsappCRM.Api.Admin;

public abstract class AdminTenantOnboardingException(string message) : InvalidOperationException(message);

public sealed class DuplicateAdminTenantException(string message) : AdminTenantOnboardingException(message);

public sealed class AdminTenantKeyVaultNotConfiguredException()
    : AdminTenantOnboardingException("Admin tenant onboarding requires WhatsApp:KeyVault:VaultUri to be configured.");

public sealed class AdminTenantSecretStoreException(string message, Exception? innerException = null)
    : AdminTenantOnboardingException(message)
{
    public Exception? InnerFailure { get; } = innerException;
}
