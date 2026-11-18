using Hangfire;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class HangfireBroadcastCampaignJobScheduler(
    IBackgroundJobClient backgroundJobClient) : IBroadcastCampaignJobScheduler
{
    public string EnqueueRunCampaign(Guid campaignId)
    {
        if (campaignId == Guid.Empty)
        {
            throw new ArgumentException("CampaignId cannot be empty.", nameof(campaignId));
        }

        return backgroundJobClient.Enqueue<IBroadcastCampaignService>(
            service => service.RunCampaignAsync(campaignId));
    }
}
