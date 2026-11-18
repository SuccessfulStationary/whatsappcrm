using System.Threading.Channels;

namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public sealed record QueuedWhatsAppWebhook(
    WhatsAppWebhookPayload Payload,
    DateTimeOffset ReceivedAt);

public interface IWhatsAppWebhookQueue
{
    ValueTask QueueAsync(QueuedWhatsAppWebhook webhook, CancellationToken cancellationToken = default);

    ValueTask<QueuedWhatsAppWebhook> DequeueAsync(CancellationToken cancellationToken);
}

public sealed class WhatsAppWebhookQueue : IWhatsAppWebhookQueue
{
    private readonly Channel<QueuedWhatsAppWebhook> _queue = Channel.CreateUnbounded<QueuedWhatsAppWebhook>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask QueueAsync(QueuedWhatsAppWebhook webhook, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(webhook);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_queue.Writer.TryWrite(webhook))
        {
            throw new InvalidOperationException("WhatsApp webhook queue is not accepting work.");
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<QueuedWhatsAppWebhook> DequeueAsync(CancellationToken cancellationToken) =>
        _queue.Reader.ReadAsync(cancellationToken);
}
