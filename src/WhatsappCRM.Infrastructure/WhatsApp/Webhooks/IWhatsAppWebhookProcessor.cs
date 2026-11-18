namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public interface IWhatsAppWebhookProcessor
{
    Task ProcessAsync(QueuedWhatsAppWebhook webhook, CancellationToken cancellationToken = default);
}
