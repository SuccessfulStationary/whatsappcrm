using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Tenants;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

public sealed class PhoneNumberHealthSyncService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    IWhatsAppTenantConfigResolver tenantConfigResolver,
    IWhatsAppApiClient whatsAppApiClient,
    ILogger<PhoneNumberHealthSyncService> logger) : IPhoneNumberHealthSyncService
{
    public const string RecurringJobId = "whatsapp-phone-number-health-sync";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SyncAllTenantsAsync()
    {
        var tenantIds = await dbContext.Tenants
            .AsNoTracking()
            .OrderBy(tenant => tenant.Id)
            .Select(tenant => tenant.Id)
            .ToListAsync()
            .ConfigureAwait(false);

        logger.LogInformation("Syncing WhatsApp phone number health for {TenantCount} tenants.", tenantIds.Count);

        foreach (var tenantId in tenantIds)
        {
            await SyncTenantAsync(tenantId).ConfigureAwait(false);
        }
    }

    public async Task<TenantPhoneNumberHealthSyncResult> SyncTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        tenantContext.SetTenantId(tenantId);
        using var logScope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["TenantId"] = tenantId
        });

        try
        {
            var tenantConfig = tenantConfigResolver.GetTenantConfig(tenantId);

            using var response = await whatsAppApiClient
                .GetPhoneNumberStatusAsync(tenantConfig, cancellationToken)
                .ConfigureAwait(false);
            var responseBody = await response.Content
                .ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var error = BuildGraphFailureMessage(responseBody, (int)response.StatusCode);
                await StoreSyncFailureAsync(tenantId, error, cancellationToken).ConfigureAwait(false);
                logger.LogWarning(
                    "WhatsApp phone number health sync failed with HTTP {StatusCode}: {Error}.",
                    (int)response.StatusCode,
                    error);

                return new TenantPhoneNumberHealthSyncResult(tenantId, false, null, null, error);
            }

            var payload = JsonSerializer.Deserialize<WhatsAppPhoneNumberStatusResponse>(responseBody, JsonOptions);
            if (payload is null)
            {
                const string error = "Graph API returned an empty phone number status response.";
                await StoreSyncFailureAsync(tenantId, error, cancellationToken).ConfigureAwait(false);
                return new TenantPhoneNumberHealthSyncResult(tenantId, false, null, null, error);
            }

            var qualityRatingRaw = Normalize(payload.QualityRating);
            var messagingLimitRaw = Normalize(payload.WhatsAppBusinessManagerMessagingLimit ?? payload.MessagingLimitTier);
            var qualityRating = PhoneNumberQualityRatingParser.ParseMetaValue(qualityRatingRaw);
            var messagingTier = MessagingTierCapabilities.ParseMetaTier(messagingLimitRaw);

            var tenant = await dbContext.Tenants
                .SingleAsync(tenant => tenant.Id == tenantId, cancellationToken)
                .ConfigureAwait(false);

            tenant.PhoneNumberQualityRating = qualityRating;
            tenant.PhoneNumberQualityRatingRaw = qualityRatingRaw;
            tenant.MessagingTier = messagingTier;
            tenant.MessagingLimitTierRaw = messagingLimitRaw;
            tenant.PhoneNumberStatusLastSyncedAt = DateTimeOffset.UtcNow;
            tenant.PhoneNumberStatusLastSyncError = null;

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            logger.LogInformation(
                "Synced WhatsApp phone number health: quality {QualityRating}, messaging tier {MessagingTier}.",
                qualityRating,
                messagingTier);

            return new TenantPhoneNumberHealthSyncResult(tenantId, true, qualityRatingRaw, messagingLimitRaw, null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            dbContext.ChangeTracker.Clear();
            var error = Truncate(exception.Message, 1024);
            await StoreSyncFailureAsync(tenantId, error, cancellationToken).ConfigureAwait(false);

            logger.LogWarning(exception, "WhatsApp phone number health sync failed.");
            return new TenantPhoneNumberHealthSyncResult(tenantId, false, null, null, error);
        }
        finally
        {
            dbContext.ChangeTracker.Clear();
        }
    }

    private async Task StoreSyncFailureAsync(
        Guid tenantId,
        string error,
        CancellationToken cancellationToken)
    {
        var tenant = await dbContext.Tenants
            .SingleOrDefaultAsync(tenant => tenant.Id == tenantId, cancellationToken)
            .ConfigureAwait(false);

        if (tenant is null)
        {
            return;
        }

        tenant.PhoneNumberStatusLastSyncError = Truncate(error, 1024);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string BuildGraphFailureMessage(string responseBody, int statusCode)
    {
        var error = TryGetError(responseBody);
        if (error is null)
        {
            return $"Graph API phone number status request failed with HTTP {statusCode}.";
        }

        var code = error.Code.HasValue ? $" code {error.Code}" : string.Empty;
        var trace = string.IsNullOrWhiteSpace(error.FbTraceId) ? string.Empty : $" trace {error.FbTraceId}";
        return Truncate($"Graph API phone number status request failed with HTTP {statusCode}{code}{trace}: {error.Message}", 1024);
    }

    private static WhatsAppError? TryGetError(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<WhatsAppErrorResponse>(responseBody, JsonOptions)?.Error;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
