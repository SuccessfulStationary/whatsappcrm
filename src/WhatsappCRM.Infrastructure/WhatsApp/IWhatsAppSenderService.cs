namespace WhatsappCRM.Infrastructure.WhatsApp;

public interface IWhatsAppSenderService
{
    Task<SendTemplateMessageResult> SendTemplateMessageOnceAsync(Guid tenantId, string toPhone, string templateName, string languageCode, List<TemplateComponent> components, CancellationToken cancellationToken = default);
    Task<SendTemplateMessageResult> SendTemplateMessageAsync(
        Guid tenantId,
        string toPhone,
        string templateName,
        string languageCode,
        List<TemplateComponent> components);

    Task<SendTemplateMessageResult> SendTemplateMessageAsync(
        Guid tenantId,
        string toPhone,
        string templateName,
        string languageCode,
        List<TemplateComponent> components,
        CancellationToken cancellationToken);

    Task<SendTextMessageResult> SendTextMessageAsync(
        Guid tenantId,
        string toPhone,
        string message,
        CancellationToken cancellationToken = default);
}
