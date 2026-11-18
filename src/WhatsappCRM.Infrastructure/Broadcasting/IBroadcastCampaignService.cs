namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface IBroadcastCampaignService
{
    Task RunCampaignAsync(Guid campaignId);
}
