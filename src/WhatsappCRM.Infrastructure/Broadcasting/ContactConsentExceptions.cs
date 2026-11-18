namespace WhatsappCRM.Infrastructure.Broadcasting;

public abstract class ContactConsentException(string message) : InvalidOperationException(message);

public sealed class InvalidContactPhoneNumberException(string message) : ContactConsentException(message);

public sealed class DuplicateContactPhoneNumberException(string message) : ContactConsentException(message);

public sealed class UnknownTenantException(Guid tenantId)
    : ContactConsentException($"Tenant '{tenantId}' was not found.");

public sealed class ContactOptedOutException(Guid tenantId, string phone)
    : ContactConsentException($"Contact '{phone}' is opted out for tenant '{tenantId}' and cannot be messaged.");
