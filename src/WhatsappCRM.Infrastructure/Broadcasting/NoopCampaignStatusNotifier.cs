namespace WhatsappCRM.Infrastructure.Broadcasting;

internal sealed class NoopCampaignStatusNotifier : ICampaignStatusNotifier
{
    public Task NotifyRecipientStatusChangedAsync(
        CampaignRecipientStatusNotification notification,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
