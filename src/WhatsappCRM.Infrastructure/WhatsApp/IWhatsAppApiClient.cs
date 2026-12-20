namespace WhatsappCRM.Infrastructure.WhatsApp;

public interface IWhatsAppApiClient
{
    Task<IReadOnlyCollection<WhatsAppMessageTemplate>> GetMessageTemplatesAsync(
        WhatsAppTenantConfig tenantConfig,
        CancellationToken cancellationToken = default);

    Uri? BaseAddress { get; }

    Task<HttpResponseMessage> SendMessageAsync<TPayload>(
        TPayload payload,
        CancellationToken cancellationToken = default)
        where TPayload : notnull;

    Task<HttpResponseMessage> SendMessageAsync<TPayload>(
        WhatsAppTenantConfig tenantConfig,
        TPayload payload,
        CancellationToken cancellationToken = default)
        where TPayload : notnull;

    Task<HttpResponseMessage> SendMessageOnceAsync<TPayload>(WhatsAppTenantConfig tenantConfig, TPayload payload, CancellationToken cancellationToken = default) where TPayload : notnull;

    Task<HttpResponseMessage> GetMessageAsync(
        string metaMessageId,
        CancellationToken cancellationToken = default);

    Task<HttpResponseMessage> GetPhoneNumberStatusAsync(
        WhatsAppTenantConfig tenantConfig,
        CancellationToken cancellationToken = default);
}
