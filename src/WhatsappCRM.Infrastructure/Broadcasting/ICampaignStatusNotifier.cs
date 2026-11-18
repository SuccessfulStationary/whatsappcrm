namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface ICampaignStatusNotifier
{
    Task NotifyRecipientStatusChangedAsync(
        CampaignRecipientStatusNotification notification,
        CancellationToken cancellationToken = default);
}
