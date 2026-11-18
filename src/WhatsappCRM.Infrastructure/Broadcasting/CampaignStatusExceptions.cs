namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class CampaignNotFoundException(Guid tenantId, Guid campaignId)
    : InvalidOperationException($"Campaign '{campaignId}' was not found for tenant '{tenantId}'.");
