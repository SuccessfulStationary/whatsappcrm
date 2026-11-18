using Microsoft.AspNetCore.SignalR;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Api.Hubs;

public sealed class SignalRCampaignStatusNotifier(
    IHubContext<CampaignStatusHub> hubContext,
    ILogger<SignalRCampaignStatusNotifier> logger) : ICampaignStatusNotifier
{
    public async Task NotifyRecipientStatusChangedAsync(
        CampaignRecipientStatusNotification notification,
        CancellationToken cancellationToken = default)
    {
        await hubContext.Clients
            .Group(CampaignStatusHub.CampaignGroup(notification.TenantId, notification.CampaignId))
            .SendAsync(CampaignStatusHub.RecipientStatusChangedEvent, notification, cancellationToken)
            .ConfigureAwait(false);

        logger.LogInformation(
            "Published campaign recipient status update for tenant {TenantId}, campaign {CampaignId}, recipient {CampaignRecipientId}.",
            notification.TenantId,
            notification.CampaignId,
            notification.CampaignRecipientId);
    }
}
