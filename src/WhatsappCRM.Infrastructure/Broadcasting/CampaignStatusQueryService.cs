using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class CampaignStatusQueryService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext) : ICampaignStatusQueryService
{
    public async Task<CampaignStatusResult> GetStatusAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantId(tenantId);
        if (campaignId == Guid.Empty)
        {
            throw new ArgumentException("CampaignId cannot be empty.", nameof(campaignId));
        }

        tenantContext.SetTenantId(tenantId);
        await EnsureTenantExistsAsync(tenantId, cancellationToken).ConfigureAwait(false);

        var campaign = await dbContext.Campaigns
            .AsNoTracking()
            .SingleOrDefaultAsync(campaign => campaign.Id == campaignId, cancellationToken)
            .ConfigureAwait(false);

        if (campaign is null)
        {
            throw new CampaignNotFoundException(tenantId, campaignId);
        }

        var aggregateCounts = await dbContext.CampaignRecipients
            .AsNoTracking()
            .Where(recipient => recipient.CampaignId == campaignId)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Pending = group.Count(recipient => recipient.Status == CampaignRecipientStatus.Pending),
                Sent = group.Count(recipient =>
                    recipient.SentAt != null ||
                    recipient.Status == CampaignRecipientStatus.Sent ||
                    recipient.Status == CampaignRecipientStatus.Delivered ||
                    recipient.Status == CampaignRecipientStatus.Read),
                Delivered = group.Count(recipient =>
                    recipient.DeliveredAt != null ||
                    recipient.Status == CampaignRecipientStatus.Delivered ||
                    recipient.Status == CampaignRecipientStatus.Read),
                Read = group.Count(recipient =>
                    recipient.ReadAt != null ||
                    recipient.Status == CampaignRecipientStatus.Read),
                Failed = group.Count(recipient =>
                    recipient.FailedAt != null ||
                    recipient.Status == CampaignRecipientStatus.Failed)
            })
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var counts = aggregateCounts is null
            ? new CampaignStatusCounts(0, 0, 0, 0, 0, 0)
            : new CampaignStatusCounts(
                aggregateCounts.Total,
                aggregateCounts.Pending,
                aggregateCounts.Sent,
                aggregateCounts.Delivered,
                aggregateCounts.Read,
                aggregateCounts.Failed);

        return new CampaignStatusResult(
            tenantId,
            campaign.Id,
            campaign.Status,
            campaign.StartedAt,
            campaign.CompletedAt,
            campaign.TargetRecipientCount,
            campaign.FailureReason,
            counts);
    }

    private async Task EnsureTenantExistsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenantExists = await dbContext.Tenants
            .AsNoTracking()
            .AnyAsync(tenant => tenant.Id == tenantId, cancellationToken)
            .ConfigureAwait(false);

        if (!tenantExists)
        {
            throw new UnknownTenantException(tenantId);
        }
    }

    private static void ValidateTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }
    }
}
