namespace WhatsappCRM.Infrastructure.Broadcasting;

public interface ICampaignStatusQueryService
{
    Task<CampaignStatusResult> GetStatusAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken = default);
}
