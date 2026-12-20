using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Infrastructure.WhatsApp;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Tenants;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class BroadcastCampaignService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    IWhatsAppSenderService whatsAppSenderService,
    IOptionsMonitor<BroadcastCampaignOptions> options,
    ILogger<BroadcastCampaignService> logger) : IBroadcastCampaignService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public async Task RunCampaignAsync(Guid campaignId)
    {
        if (campaignId == Guid.Empty)
        {
            throw new ArgumentException("CampaignId cannot be empty.", nameof(campaignId));
        }

        var campaignTenantId = await ResolveCampaignTenantIdAsync(campaignId).ConfigureAwait(false);
        tenantContext.SetTenantId(campaignTenantId);

        using var logScope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["TenantId"] = campaignTenantId,
            ["CampaignId"] = campaignId
        });

        logger.LogInformation("Starting broadcast campaign job.");

        try
        {
            var summary = await RunTenantScopedCampaignAsync(campaignId).ConfigureAwait(false);
            logger.LogInformation(
                "Finished broadcast campaign job with {TargetRecipientCount} targets, {SentCount} sent, {FailedCount} failed.",
                summary.TargetRecipientCount,
                summary.SentCount,
                summary.FailedCount);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Broadcast campaign job failed.");
            throw;
        }
    }

    private async Task<BroadcastCampaignRunSummary> RunTenantScopedCampaignAsync(Guid campaignId)
    {
        var campaign = await dbContext.Campaigns
            .Include(campaign => campaign.MessageTemplate)
            .SingleOrDefaultAsync(campaign => campaign.Id == campaignId)
            .ConfigureAwait(false);

        if (campaign is null)
        {
            throw new InvalidOperationException($"Campaign '{campaignId}' was not found for tenant '{tenantContext.TenantId}'.");
        }

        if (campaign.Status == CampaignStatus.Canceled)
        {
            throw new InvalidOperationException($"Campaign '{campaignId}' is canceled and cannot be run.");
        }

        if (campaign.Status == CampaignStatus.Completed)
        {
            return new BroadcastCampaignRunSummary(
                campaign.Id,
                campaign.TenantId,
                campaign.TargetRecipientCount,
                campaign.SentCount,
                campaign.FailedCount,
                campaign.FailureReason);
        }

        try
        {
            return await RunLoadedCampaignAsync(campaign).ConfigureAwait(false);
        }
        catch (Exception exception) when (campaign.Status is not CampaignStatus.Canceled and not CampaignStatus.Completed and not CampaignStatus.Failed)
        {
            await MarkCampaignFailedAsync(
                    campaign,
                    campaign.TargetRecipientCount,
                    campaign.SentCount,
                    campaign.FailedCount,
                    exception.Message)
                .ConfigureAwait(false);

            throw;
        }
    }

    private async Task<BroadcastCampaignRunSummary> RunLoadedCampaignAsync(Campaign campaign)
    {
        var tenant = await dbContext.Tenants
            .AsNoTracking()
            .SingleAsync(tenant => tenant.Id == campaign.TenantId)
            .ConfigureAwait(false);

        var matchingContacts = await GetMatchingOptedInContactsAsync(campaign).ConfigureAwait(false);
        var targetRecipientCount = matchingContacts.Count;
        var tierCapacity = MessagingTierCapabilities.GetRecipientLimit(tenant.MessagingTier);

        if (targetRecipientCount > tierCapacity)
        {
            var failureReason = tenant.MessagingTier == MessagingTier.Unknown
                ? $"Campaign has {targetRecipientCount} opted-in recipients, but tenant messaging tier is Unknown."
                : $"Campaign has {targetRecipientCount} opted-in recipients, which exceeds tenant messaging tier {tenant.MessagingTier} capacity {tierCapacity}.";

            await MarkCampaignFailedAsync(campaign, targetRecipientCount, 0, 0, failureReason).ConfigureAwait(false);
            throw new InvalidOperationException(failureReason);
        }

        campaign.Status = CampaignStatus.Sending;
        campaign.StartedAt = DateTimeOffset.UtcNow;
        campaign.CompletedAt = null;
        campaign.TargetRecipientCount = targetRecipientCount;
        campaign.SentCount = 0;
        campaign.FailedCount = 0;
        campaign.FailureReason = null;

        await dbContext.SaveChangesAsync().ConfigureAwait(false);

        var recipients = await EnsureCampaignRecipientsAsync(campaign, matchingContacts).ConfigureAwait(false);
        await SendRecipientsInBatchesAsync(campaign, tenant.MessagingTier, recipients).ConfigureAwait(false);

        var sentCount = recipients.Count(IsSentOrAccepted);
        var failedCount = recipients.Count(recipient => recipient.Status == CampaignRecipientStatus.Failed);
        var finalFailureReason = failedCount == 0
            ? null
            : $"{failedCount} of {targetRecipientCount} campaign recipients failed.";

        campaign.Status = failedCount == 0 ? CampaignStatus.Completed : CampaignStatus.Failed;
        campaign.CompletedAt = DateTimeOffset.UtcNow;
        campaign.TargetRecipientCount = targetRecipientCount;
        campaign.SentCount = sentCount;
        campaign.FailedCount = failedCount;
        campaign.FailureReason = finalFailureReason;

        await dbContext.SaveChangesAsync().ConfigureAwait(false);

        return new BroadcastCampaignRunSummary(
            campaign.Id,
            campaign.TenantId,
            targetRecipientCount,
            sentCount,
            failedCount,
            finalFailureReason);
    }

    private async Task<Guid> ResolveCampaignTenantIdAsync(Guid campaignId)
    {
        var campaign = await dbContext.Campaigns
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(campaign => campaign.Id == campaignId)
            .Select(campaign => new { campaign.TenantId })
            .SingleOrDefaultAsync()
            .ConfigureAwait(false);

        return campaign?.TenantId
            ?? throw new InvalidOperationException($"Campaign '{campaignId}' was not found.");
    }

    private async Task<List<Contact>> GetMatchingOptedInContactsAsync(Campaign campaign)
    {
        var filter = CampaignSegmentFilter.Parse(campaign.SegmentFilterJson);
        var optedInContacts = await dbContext.Contacts
            .Where(contact => contact.OptInStatus == OptInStatus.OptedIn)
            .OrderBy(contact => contact.Id)
            .ToListAsync()
            .ConfigureAwait(false);

        return optedInContacts
            .Where(filter.Matches)
            .ToList();
    }

    private async Task<List<CampaignRecipient>> EnsureCampaignRecipientsAsync(
        Campaign campaign,
        IReadOnlyCollection<Contact> matchingContacts)
    {
        if (matchingContacts.Count == 0)
        {
            return [];
        }

        var contactIds = matchingContacts.Select(contact => contact.Id).ToHashSet();
        var existingRecipients = await dbContext.CampaignRecipients
            .Include(recipient => recipient.Contact)
            .Where(recipient => recipient.CampaignId == campaign.Id && contactIds.Contains(recipient.ContactId))
            .ToListAsync()
            .ConfigureAwait(false);

        var existingContactIds = existingRecipients
            .Select(recipient => recipient.ContactId)
            .ToHashSet();
        var newRecipients = new List<CampaignRecipient>();

        foreach (var contact in matchingContacts.Where(contact => !existingContactIds.Contains(contact.Id)))
        {
            var recipient = new CampaignRecipient
            {
                Id = Guid.NewGuid(),
                TenantId = campaign.TenantId,
                CampaignId = campaign.Id,
                Campaign = campaign,
                ContactId = contact.Id,
                Contact = contact,
                Status = CampaignRecipientStatus.Pending,
                AutoRetryEnabled = true
            };

            dbContext.CampaignRecipients.Add(recipient);
            newRecipients.Add(recipient);
        }

        if (newRecipients.Count > 0)
        {
            await dbContext.SaveChangesAsync().ConfigureAwait(false);
        }

        existingRecipients.AddRange(newRecipients);
        return existingRecipients
            .OrderBy(recipient => recipient.ContactId)
            .ToList();
    }

    private async Task SendRecipientsInBatchesAsync(
        Campaign campaign,
        MessagingTier messagingTier,
        IReadOnlyCollection<CampaignRecipient> recipients)
    {
        var sendableRecipients = recipients
            .Where(recipient => !IsSentOrAccepted(recipient) && (!recipient.AutoRetryEnabled || recipient.RetryState == "None"))
            .ToList();
        var batchSize = options.CurrentValue.GetBatchSize();
        var delayBetweenBatches = options.CurrentValue.GetDelayBetweenBatches(messagingTier);
        var batches = sendableRecipients.Chunk(batchSize).ToList();

        for (var batchIndex = 0; batchIndex < batches.Count; batchIndex++)
        {
            using var batchScope = logger.BeginScope(new Dictionary<string, object?>
            {
                ["BatchIndex"] = batchIndex + 1,
                ["BatchSize"] = batches[batchIndex].Length
            });

            logger.LogInformation("Sending broadcast campaign batch.");

            foreach (var recipient in batches[batchIndex])
            {
                await SendToRecipientAsync(campaign, recipient).ConfigureAwait(false);
                await dbContext.SaveChangesAsync().ConfigureAwait(false);
            }

            if (batchIndex < batches.Count - 1 && delayBetweenBatches > TimeSpan.Zero)
            {
                logger.LogInformation(
                    "Delaying {DelaySeconds} seconds before next broadcast campaign batch.",
                    delayBetweenBatches.TotalSeconds);

                await Task.Delay(delayBetweenBatches).ConfigureAwait(false);
            }
        }
    }

    private async Task SendToRecipientAsync(Campaign campaign, CampaignRecipient recipient)
    {
        CampaignDeliveryAttempt? attempt = null;
        if (recipient.AutoRetryEnabled)
        {
            attempt = await dbContext.CampaignDeliveryAttempts.SingleOrDefaultAsync(a => a.CampaignRecipientId == recipient.Id && a.AttemptNumber == 0).ConfigureAwait(false);
            if (attempt is not null && attempt.Status == "Sending")
            {
                recipient.Status = CampaignRecipientStatus.Failed;
                recipient.RetryState = "Uncertain";
                recipient.RetryStopReason = "The initial send was interrupted. Review its outcome before sending again.";
                recipient.ErrorDetails = recipient.RetryStopReason;
                attempt.Status = "Uncertain";
                attempt.UpdatedAt = DateTimeOffset.UtcNow;
                return;
            }
            if (attempt is null)
            {
                attempt = new CampaignDeliveryAttempt { Id = Guid.NewGuid(), TenantId = campaign.TenantId, CampaignRecipientId = recipient.Id, AttemptNumber = 0, StartedAt = DateTimeOffset.UtcNow };
                dbContext.CampaignDeliveryAttempts.Add(attempt);
                await dbContext.SaveChangesAsync().ConfigureAwait(false);
            }
        }
        try
        {
            var result = await whatsAppSenderService.SendTemplateMessageAsync(
                    campaign.TenantId,
                    recipient.Contact.Phone,
                    campaign.TemplateNameSnapshot,
                    campaign.TemplateLanguageSnapshot,
                    JsonSerializer.Deserialize<List<TemplateComponent>>(campaign.TemplateComponentsJson, JsonOptions) ?? [])
                .ConfigureAwait(false);

            if (result.Succeeded && !string.IsNullOrWhiteSpace(result.MessageId))
            {
                recipient.MetaMessageId = result.MessageId;
                recipient.Status = CampaignRecipientStatus.Sent;
                recipient.SentAt = DateTimeOffset.UtcNow;
                recipient.FailedAt = null;
                recipient.LastStatusEventAt = null;
                recipient.ErrorCode = null;
                recipient.ErrorTitle = null;
                recipient.ErrorDetails = null;
                if (attempt is not null) { attempt.Status = "Accepted"; attempt.MetaMessageId = result.MessageId; attempt.UpdatedAt = DateTimeOffset.UtcNow; }

                logger.LogInformation(
                    "Campaign recipient {CampaignRecipientId} accepted by Meta with message ID {MetaMessageId}.",
                    recipient.Id,
                    result.MessageId);

                return;
            }

            recipient.Status = CampaignRecipientStatus.Failed;
            recipient.FailedAt = DateTimeOffset.UtcNow;
            recipient.ErrorCode = Limit(result.ErrorCode, 64);
            recipient.ErrorTitle = null;
            recipient.ErrorDetails = Limit(result.ErrorMessage, 2048);
            CampaignRetryPolicy.RecordFailure(recipient, DateTimeOffset.UtcNow);
            if (attempt is not null) { attempt.Status = "Failed"; attempt.ErrorCode = recipient.ErrorCode; attempt.ErrorDetails = recipient.ErrorDetails; attempt.UpdatedAt = DateTimeOffset.UtcNow; }

            logger.LogWarning(
                "Campaign recipient {CampaignRecipientId} failed with status {StatusCode}, error code {ErrorCode}, trace {FbTraceId}.",
                recipient.Id,
                (int)result.StatusCode,
                result.ErrorCode,
                result.FbTraceId);
        }
        catch (Exception exception)
        {
            recipient.Status = CampaignRecipientStatus.Failed;
            recipient.FailedAt = DateTimeOffset.UtcNow;
            recipient.ErrorCode = null;
            recipient.ErrorTitle = null;
            recipient.ErrorDetails = "The application could not send this message. Check the API logs.";
            if (recipient.AutoRetryEnabled) { recipient.RetryState = "Uncertain"; recipient.NextRetryAt = null; recipient.RetryStopReason = "The send outcome is unknown. Review before sending again."; }
            if (attempt is not null) { attempt.Status = "Uncertain"; attempt.ErrorDetails = recipient.ErrorDetails; attempt.UpdatedAt = DateTimeOffset.UtcNow; }

            logger.LogError(
                exception,
                "Campaign recipient {CampaignRecipientId} failed while sending template message.",
                recipient.Id);
        }
    }

    private async Task MarkCampaignFailedAsync(
        Campaign campaign,
        int targetRecipientCount,
        int sentCount,
        int failedCount,
        string failureReason)
    {
        campaign.Status = CampaignStatus.Failed;
        campaign.CompletedAt = DateTimeOffset.UtcNow;
        campaign.TargetRecipientCount = targetRecipientCount;
        campaign.SentCount = sentCount;
        campaign.FailedCount = failedCount;
        campaign.FailureReason = failureReason;

        await dbContext.SaveChangesAsync().ConfigureAwait(false);
    }

    private static bool IsSentOrAccepted(CampaignRecipient recipient) =>
        recipient.Status is (CampaignRecipientStatus.Sent or CampaignRecipientStatus.Delivered or CampaignRecipientStatus.Read) &&
        !string.IsNullOrWhiteSpace(recipient.MetaMessageId);

    private static string? Limit(string? value, int length) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= length ? value : value[..length];

}
