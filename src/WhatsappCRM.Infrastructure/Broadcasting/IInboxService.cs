namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface IInboxService
{
    Task<TenantInboxResult> GetActiveInboxAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task<InboxReplyResult> ReplyAsync(
        Guid tenantId,
        Guid contactId,
        string message,
        CancellationToken cancellationToken = default);
}
