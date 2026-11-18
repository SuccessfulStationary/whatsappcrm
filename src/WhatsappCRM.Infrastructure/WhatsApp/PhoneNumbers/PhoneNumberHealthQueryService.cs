using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Tenants;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

public sealed class PhoneNumberHealthQueryService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    IOptionsMonitor<PhoneNumberHealthOptions> options) : IPhoneNumberHealthQueryService
{
    public async Task<TenantPhoneNumberHealthResult> GetTenantHealthAsync(
        Guid tenantId,
        int? recipientCount = null,
        CancellationToken cancellationToken = default)
    {
        ValidateInputs(tenantId, recipientCount);
        tenantContext.SetTenantId(tenantId);

        var tenant = await dbContext.Tenants
            .AsNoTracking()
            .SingleOrDefaultAsync(tenant => tenant.Id == tenantId, cancellationToken)
            .ConfigureAwait(false);

        if (tenant is null)
        {
            throw new UnknownTenantException(tenantId);
        }

        var recipientLimit = MessagingTierCapabilities.GetDashboardRecipientLimit(tenant.MessagingTier);
        var isUnlimited = tenant.MessagingTier == MessagingTier.Unlimited;
        var wouldExceed = recipientCount.HasValue
            ? !isUnlimited && recipientCount.Value > MessagingTierCapabilities.GetRecipientLimit(tenant.MessagingTier)
            : (bool?)null;
        var staleAfter = options.CurrentValue.GetStaleAfter();
        var isStale = tenant.PhoneNumberStatusLastSyncedAt is null ||
            tenant.PhoneNumberStatusLastSyncedAt.Value < DateTimeOffset.UtcNow.Subtract(staleAfter);

        return new TenantPhoneNumberHealthResult(
            tenant.Id,
            tenant.PhoneNumberId,
            tenant.PhoneNumberQualityRating.ToString(),
            tenant.PhoneNumberQualityRatingRaw,
            tenant.MessagingTier.ToString(),
            tenant.MessagingLimitTierRaw,
            recipientLimit,
            isUnlimited,
            tenant.PhoneNumberStatusLastSyncedAt,
            isStale,
            tenant.PhoneNumberStatusLastSyncError,
            recipientCount,
            wouldExceed,
            BuildWarning(tenant, recipientCount, wouldExceed, isStale));
    }

    private static string? BuildWarning(
        Tenant tenant,
        int? recipientCount,
        bool? wouldExceed,
        bool isStale)
    {
        if (!string.IsNullOrWhiteSpace(tenant.PhoneNumberStatusLastSyncError))
        {
            return $"Phone number status sync is failing: {tenant.PhoneNumberStatusLastSyncError}";
        }

        if (isStale)
        {
            return "Phone number quality and messaging tier cache is stale; refresh before launching a campaign.";
        }

        if (tenant.MessagingTier == MessagingTier.Unknown)
        {
            return "Current messaging tier is Unknown; refresh phone number health before launching a campaign.";
        }

        if (tenant.PhoneNumberQualityRating == PhoneNumberQualityRating.Red)
        {
            return "Phone number quality rating is Red; avoid launching broadcast campaigns until quality recovers.";
        }

        if (wouldExceed == true && recipientCount.HasValue)
        {
            var capacity = MessagingTierCapabilities.GetRecipientLimit(tenant.MessagingTier);
            return $"Requested recipient count {recipientCount.Value} exceeds current messaging tier {tenant.MessagingTier} capacity {capacity}.";
        }

        return null;
    }

    private static void ValidateInputs(Guid tenantId, int? recipientCount)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        if (recipientCount < 0)
        {
            throw new ArgumentException("Recipient count cannot be negative.", nameof(recipientCount));
        }
    }
}
