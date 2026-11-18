namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface IBroadcastCampaignJobScheduler
{
    string EnqueueRunCampaign(Guid campaignId);
}
