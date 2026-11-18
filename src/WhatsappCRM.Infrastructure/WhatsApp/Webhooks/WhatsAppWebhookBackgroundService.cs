using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public sealed class WhatsAppWebhookBackgroundService(
    IWhatsAppWebhookQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<WhatsAppWebhookBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            QueuedWhatsAppWebhook webhook;

            try
            {
                webhook = await queue.DequeueAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IWhatsAppWebhookProcessor>();

                await processor.ProcessAsync(webhook, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled error while processing queued WhatsApp webhook.");
            }
        }
    }
}
