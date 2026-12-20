using System.Text.Json;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Infrastructure.WhatsApp;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class CampaignRetryWorker(
    WhatsappCrmDbContext db,
    IWritableTenantContext tenantContext,
    TenantMessageTemplateService templates,
    IWhatsAppSenderService sender,
    ILogger<CampaignRetryWorker> logger)
{
    public const string RecurringJobId = "broadcast-failed-recipient-retries";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [AutomaticRetry(Attempts = 0)]
    public async Task RunDueAsync()
    {
        var now = DateTimeOffset.UtcNow;
        // A worker may have stopped after starting a request. Never automatically resend an unknown outcome.
        await db.CampaignRecipients.IgnoreQueryFilters()
            .Where(r => (r.RetryState == "Preparing" || r.RetryState == "Sending") && r.RetryClaimedAt < now.AddMinutes(-15))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RetryState, "Uncertain")
                .SetProperty(r => r.RetryStopReason, "The retry was interrupted. Review its outcome before sending again.")
                .SetProperty(r => r.NextRetryAt, (DateTimeOffset?)null)).ConfigureAwait(false);

        var due = await db.CampaignRecipients.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.AutoRetryEnabled && r.RetryState == "Scheduled" && r.NextRetryAt <= now && r.RetryCount < CampaignRetryPolicy.MaxRetries)
            .OrderBy(r => r.NextRetryAt).Select(r => new { r.Id, r.TenantId }).Take(100).ToListAsync().ConfigureAwait(false);
        foreach (var item in due)
        {
            tenantContext.SetTenantId(item.TenantId);
            try { await ProcessOneAsync(item.Id).ConfigureAwait(false); }
            catch (Exception ex) { logger.LogError(ex, "Could not process scheduled retry for campaign recipient {RecipientId}.", item.Id); }
            finally { db.ChangeTracker.Clear(); }
        }
    }

    private async Task ProcessOneAsync(Guid id)
    {
        var now = DateTimeOffset.UtcNow;
        var claimed = await db.CampaignRecipients.Where(r => r.Id == id && r.AutoRetryEnabled && r.RetryState == "Scheduled" && r.NextRetryAt <= now && r.RetryCount < CampaignRetryPolicy.MaxRetries)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RetryState, "Preparing").SetProperty(r => r.RetryClaimedAt, now)).ConfigureAwait(false);
        if (claimed == 0) return;

        var recipient = await db.CampaignRecipients.Include(r => r.Contact).Include(r => r.Campaign).SingleAsync(r => r.Id == id).ConfigureAwait(false);
        if (recipient.Status != CampaignRecipientStatus.Failed || recipient.DeliveredAt is not null || recipient.ReadAt is not null)
        { await StopAsync(recipient, "The message is no longer awaiting a retry."); return; }
        if (recipient.Contact.OptInStatus != OptInStatus.OptedIn)
        { await StopAsync(recipient, "The contact is no longer opted in."); return; }
        if (recipient.Campaign.Status == CampaignStatus.Canceled)
        { await StopAsync(recipient, "The campaign was canceled."); return; }

        try
        {
            var current = await templates.SyncAsync(recipient.TenantId, CancellationToken.None).ConfigureAwait(false);
            var template = current.SingleOrDefault(t => t.Id == recipient.Campaign.MetaTemplateIdSnapshot);
            if (template is null || !string.Equals(template.Status, "APPROVED", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(template.Category, "MARKETING", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(template.ComponentsJson, recipient.Campaign.TemplateDefinitionSnapshotJson, StringComparison.Ordinal))
            { await StopAsync(recipient, "The campaign template changed or is no longer approved. Review before sending."); return; }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not verify template for campaign retry {RecipientId}.", id);
            await StopAsync(recipient, "The template could not be verified. Review before sending."); return;
        }

        // Recheck consent, campaign and delivery state when moving from preparation to a single send attempt.
        var ready = await db.CampaignRecipients.Where(r => r.Id == id && r.RetryState == "Preparing" && r.Status == CampaignRecipientStatus.Failed &&
                r.Contact.OptInStatus == OptInStatus.OptedIn && r.DeliveredAt == null && r.ReadAt == null && r.Campaign.Status != CampaignStatus.Canceled)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RetryState, "Sending").SetProperty(r => r.RetryCount, r => r.RetryCount + 1)
                .SetProperty(r => r.NextRetryAt, (DateTimeOffset?)null).SetProperty(r => r.RetryClaimedAt, DateTimeOffset.UtcNow)).ConfigureAwait(false);
        db.ChangeTracker.Clear();
        if (ready == 0)
        {
            var current = await db.CampaignRecipients.SingleAsync(r => r.Id == id).ConfigureAwait(false);
            if (current.RetryState == "Preparing") await StopAsync(current, "The contact, campaign, or delivery status changed before sending.");
            return;
        }

        recipient = await db.CampaignRecipients.Include(r => r.Contact).Include(r => r.Campaign).SingleAsync(r => r.Id == id).ConfigureAwait(false);
        var attempt = new CampaignDeliveryAttempt { Id = Guid.NewGuid(), TenantId = recipient.TenantId, CampaignRecipientId = id, AttemptNumber = recipient.RetryCount, StartedAt = DateTimeOffset.UtcNow };
        db.CampaignDeliveryAttempts.Add(attempt);
        await db.SaveChangesAsync().ConfigureAwait(false);

        try
        {
            var components = JsonSerializer.Deserialize<List<TemplateComponent>>(recipient.Campaign.TemplateComponentsJson, JsonOptions) ?? [];
            var result = await sender.SendTemplateMessageOnceAsync(recipient.TenantId, recipient.Contact.Phone, recipient.Campaign.TemplateNameSnapshot, recipient.Campaign.TemplateLanguageSnapshot, components).ConfigureAwait(false);
            var observedAt = DateTimeOffset.UtcNow;
            attempt.UpdatedAt = observedAt;
            if (result.Succeeded && !string.IsNullOrWhiteSpace(result.MessageId))
            {
                attempt.Status = "Accepted"; attempt.MetaMessageId = result.MessageId;
                await db.SaveChangesAsync().ConfigureAwait(false);
                await db.CampaignRecipients.Where(r => r.Id == id && r.RetryState == "Sending" && r.DeliveredAt == null && r.ReadAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.MetaMessageId, result.MessageId).SetProperty(r => r.SentAt, observedAt)
                        .SetProperty(r => r.Status, CampaignRecipientStatus.Sent).SetProperty(r => r.FailedAt, (DateTimeOffset?)null)
                        .SetProperty(r => r.LastStatusEventAt, (DateTimeOffset?)null).SetProperty(r => r.ErrorCode, (string?)null)
                        .SetProperty(r => r.ErrorTitle, (string?)null).SetProperty(r => r.ErrorDetails, (string?)null)
                        .SetProperty(r => r.RetryState, "WaitingForDelivery").SetProperty(r => r.RetryClaimedAt, (DateTimeOffset?)null)).ConfigureAwait(false);
            }
            else if (!result.Succeeded)
            {
                attempt.Status = "Failed"; attempt.ErrorCode = Limit(result.ErrorCode, 64); attempt.ErrorDetails = Limit(result.ErrorMessage, 2048);
                await db.SaveChangesAsync().ConfigureAwait(false);
                var canRetry = CampaignRetryPolicy.IsTemporary(attempt.ErrorCode);
                var retryState = !canRetry ? "NotRetryable" : recipient.RetryCount >= CampaignRetryPolicy.MaxRetries ? "Exhausted" : "Scheduled";
                var reason = !canRetry ? "This error requires review before sending again." : retryState == "Exhausted" ? "The maximum of three retries has been reached." : null;
                DateTimeOffset? next = retryState == "Scheduled" ? observedAt.AddHours(24) : null;
                await db.CampaignRecipients.Where(r => r.Id == id && r.RetryState == "Sending" && r.DeliveredAt == null && r.ReadAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, CampaignRecipientStatus.Failed).SetProperty(r => r.FailedAt, observedAt)
                        .SetProperty(r => r.ErrorCode, attempt.ErrorCode).SetProperty(r => r.ErrorTitle, (string?)null).SetProperty(r => r.ErrorDetails, attempt.ErrorDetails)
                        .SetProperty(r => r.RetryState, retryState).SetProperty(r => r.RetryStopReason, reason).SetProperty(r => r.NextRetryAt, next)
                        .SetProperty(r => r.RetryClaimedAt, (DateTimeOffset?)null)).ConfigureAwait(false);
            }
            else
            {
                attempt.Status = "Uncertain";
                await db.SaveChangesAsync().ConfigureAwait(false);
                await MarkUncertainAsync(id, "Meta returned no message ID. Review the outcome before sending again.").ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Retry outcome is unknown for campaign recipient {RecipientId}.", id);
            db.ChangeTracker.Clear();
            var savedAttempt = await db.CampaignDeliveryAttempts.SingleAsync(a => a.Id == attempt.Id).ConfigureAwait(false);
            if (savedAttempt.Status == "Sending") { savedAttempt.Status = "Uncertain"; savedAttempt.UpdatedAt = DateTimeOffset.UtcNow; }
            await db.SaveChangesAsync().ConfigureAwait(false);
            await MarkUncertainAsync(id, "The send outcome is unknown. Review before sending again.").ConfigureAwait(false);
        }
    }

    private async Task MarkUncertainAsync(Guid id, string reason) =>
        _ = await db.CampaignRecipients.Where(r => r.Id == id && r.RetryState == "Sending" && r.DeliveredAt == null && r.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RetryState, "Uncertain").SetProperty(r => r.RetryStopReason, reason)
                .SetProperty(r => r.NextRetryAt, (DateTimeOffset?)null).SetProperty(r => r.RetryClaimedAt, (DateTimeOffset?)null)).ConfigureAwait(false);

    private async Task StopAsync(CampaignRecipient recipient, string reason)
    {
        await db.CampaignRecipients.Where(r => r.Id == recipient.Id && r.RetryState == "Preparing")
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RetryState, "Stopped").SetProperty(r => r.RetryStopReason, reason)
                .SetProperty(r => r.NextRetryAt, (DateTimeOffset?)null).SetProperty(r => r.RetryClaimedAt, (DateTimeOffset?)null)).ConfigureAwait(false);
    }

    private static string? Limit(string? text, int max) => string.IsNullOrWhiteSpace(text) ? null : text.Length <= max ? text : text[..max];
}
