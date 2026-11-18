namespace WhatsappCRM.Infrastructure.Broadcasting;

public abstract class InboxException(string message) : InvalidOperationException(message);

public sealed class InboxContactNotFoundException(Guid tenantId, Guid contactId)
    : InboxException($"Contact '{contactId}' was not found for tenant '{tenantId}'.");

public sealed class InboxReplyWindowExpiredException(Guid tenantId, Guid contactId)
    : InboxException($"The 24-hour customer service window has expired for contact '{contactId}' in tenant '{tenantId}'. Use a template message instead.");
