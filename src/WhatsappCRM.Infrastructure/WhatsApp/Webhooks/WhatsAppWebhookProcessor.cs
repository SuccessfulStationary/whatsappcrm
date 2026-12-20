using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Campaigns;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Broadcasting.InboundMessages;
using WhatsappCRM.Modules.Tenants;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public sealed class WhatsAppWebhookProcessor(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    ICampaignStatusQueryService campaignStatusQueryService,
    ICampaignStatusNotifier campaignStatusNotifier,
    IWhatsAppSenderService whatsAppSenderService,
    ILogger<WhatsAppWebhookProcessor> logger) : IWhatsAppWebhookProcessor
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ProcessAsync(QueuedWhatsAppWebhook webhook, CancellationToken cancellationToken = default)
    {
        foreach (var change in webhook.Payload.Entry.SelectMany(entry => entry.Changes))
        {
            var value = change.Value;
            var phoneNumberId = value?.Metadata?.PhoneNumberId?.Trim();
            if (string.IsNullOrWhiteSpace(phoneNumberId))
            {
                logger.LogWarning("Skipping WhatsApp webhook change without metadata.phone_number_id.");
                continue;
            }

            var tenant = await ResolveTenantAsync(phoneNumberId, cancellationToken).ConfigureAwait(false);
            if (tenant is null)
            {
                logger.LogWarning(
                    "Skipping WhatsApp webhook change for unknown Meta phone number ID {PhoneNumberId}.",
                    phoneNumberId);
                continue;
            }

            tenantContext.SetTenantId(tenant.Id);
            using var scope = logger.BeginScope(new Dictionary<string, object?>
            {
                ["TenantId"] = tenant.Id,
                ["PhoneNumberId"] = phoneNumberId
            });

            var statusChanges = await ProcessStatusesAsync(tenant.Id, value?.Statuses ?? [], webhook.ReceivedAt, cancellationToken)
                .ConfigureAwait(false);
            var autoReplyCandidates = await ProcessInboundMessagesAsync(tenant.Id, value?.Messages ?? [], webhook.ReceivedAt, cancellationToken)
                .ConfigureAwait(false);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await SendAutoRepliesAsync(tenant.Id, autoReplyCandidates, cancellationToken).ConfigureAwait(false);
            await NotifyRecipientStatusChangesAsync(statusChanges, cancellationToken).ConfigureAwait(false);

            dbContext.ChangeTracker.Clear();
        }
    }

    private Task<Tenant?> ResolveTenantAsync(string phoneNumberId, CancellationToken cancellationToken) =>
        dbContext.Tenants
            .AsNoTracking()
            .SingleOrDefaultAsync(tenant => tenant.PhoneNumberId == phoneNumberId, cancellationToken);

    private async Task<IReadOnlyCollection<RecipientStatusChange>> ProcessStatusesAsync(
        Guid tenantId,
        IReadOnlyCollection<WhatsAppWebhookStatus> statuses,
        DateTimeOffset webhookReceivedAt,
        CancellationToken cancellationToken)
    {
        var statusChanges = new List<RecipientStatusChange>();

        foreach (var statusEvent in statuses)
        {
            var metaMessageId = statusEvent.Id?.Trim();
            if (string.IsNullOrWhiteSpace(metaMessageId))
            {
                logger.LogWarning("Skipping WhatsApp status event without message ID.");
                continue;
            }

            var recipient = await dbContext.CampaignRecipients
                .SingleOrDefaultAsync(recipient => recipient.MetaMessageId == metaMessageId, cancellationToken)
                .ConfigureAwait(false);

            if (recipient is null)
            {
                logger.LogWarning(
                    "No CampaignRecipient matched WhatsApp status {Status} for Meta message ID {MetaMessageId}.",
                    statusEvent.Status,
                    metaMessageId);
                continue;
            }

            var eventAt = ParseMetaTimestamp(statusEvent.Timestamp, webhookReceivedAt);
            if (!ApplyRecipientStatus(recipient, statusEvent, eventAt))
            {
                logger.LogWarning(
                    "Skipping unsupported or unchanged WhatsApp status {Status} for CampaignRecipient {CampaignRecipientId}.",
                    statusEvent.Status,
                    recipient.Id);
                continue;
            }

            statusChanges.Add(new RecipientStatusChange(
                tenantId,
                recipient.CampaignId,
                recipient.Id,
                recipient.ContactId,
                recipient.MetaMessageId,
                recipient.Status,
                eventAt,
                recipient.SentAt,
                recipient.DeliveredAt,
                recipient.ReadAt,
                recipient.FailedAt));

            logger.LogInformation(
                "Applied WhatsApp status {Status} to CampaignRecipient {CampaignRecipientId} for Meta message ID {MetaMessageId}.",
                statusEvent.Status,
                recipient.Id,
                metaMessageId);
        }

        return statusChanges;
    }

    private async Task NotifyRecipientStatusChangesAsync(
        IReadOnlyCollection<RecipientStatusChange> statusChanges,
        CancellationToken cancellationToken)
    {
        foreach (var statusChange in statusChanges)
        {
            var aggregate = await campaignStatusQueryService
                .GetStatusAsync(statusChange.TenantId, statusChange.CampaignId, cancellationToken)
                .ConfigureAwait(false);

            await campaignStatusNotifier
                .NotifyRecipientStatusChangedAsync(
                    new CampaignRecipientStatusNotification(
                        statusChange.TenantId,
                        statusChange.CampaignId,
                        statusChange.CampaignRecipientId,
                        statusChange.ContactId,
                        statusChange.MetaMessageId,
                        statusChange.Status,
                        statusChange.EventAt,
                        statusChange.SentAt,
                        statusChange.DeliveredAt,
                        statusChange.ReadAt,
                        statusChange.FailedAt,
                        aggregate),
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task<IReadOnlyCollection<AutoReplyCandidate>> ProcessInboundMessagesAsync(
        Guid tenantId,
        IReadOnlyCollection<WhatsAppWebhookMessage> messages,
        DateTimeOffset webhookReceivedAt,
        CancellationToken cancellationToken)
    {
        var autoReplies = new List<AutoReplyCandidate>();
        foreach (var inboundEvent in messages)
        {
            var metaMessageId = inboundEvent.Id?.Trim();
            var fromPhone = NormalizePhone(inboundEvent.From);

            if (string.IsNullOrWhiteSpace(metaMessageId) || string.IsNullOrWhiteSpace(fromPhone))
            {
                logger.LogWarning("Skipping inbound WhatsApp message without message ID or sender phone.");
                continue;
            }

            var receivedAt = ParseMetaTimestamp(inboundEvent.Timestamp, webhookReceivedAt);
            var (contact, isNewConversation) = await GetOrCreateContactAsync(tenantId, fromPhone, receivedAt, cancellationToken)
                .ConfigureAwait(false);
            var payloadJson = JsonSerializer.Serialize(inboundEvent, JsonOptions);
            var textBody = ExtractTextBody(inboundEvent);
            var type = string.IsNullOrWhiteSpace(inboundEvent.Type) ? "unknown" : inboundEvent.Type.Trim();

            var inboundMessage = await dbContext.InboundMessages
                .SingleOrDefaultAsync(message => message.MetaMessageId == metaMessageId, cancellationToken)
                .ConfigureAwait(false);

            if (inboundMessage is null)
            {
                dbContext.InboundMessages.Add(new InboundMessage
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ContactId = contact.Id,
                    Contact = contact,
                    MetaMessageId = metaMessageId,
                    FromPhone = fromPhone,
                    Type = type,
                    TextBody = textBody,
                    PayloadJson = payloadJson,
                    ReceivedAt = receivedAt,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                autoReplies.Add(new AutoReplyCandidate(contact.Id, fromPhone, textBody, receivedAt, isNewConversation));
            }
            else
            {
                inboundMessage.ContactId = contact.Id;
                inboundMessage.FromPhone = fromPhone;
                inboundMessage.Type = type;
                inboundMessage.TextBody = textBody;
                inboundMessage.PayloadJson = payloadJson;
                inboundMessage.ReceivedAt = receivedAt;
                inboundMessage.UpdatedAt = DateTimeOffset.UtcNow;
            }

            logger.LogInformation(
                "Upserted inbound WhatsApp message {MetaMessageId} for Contact {ContactId}.",
                metaMessageId,
                contact.Id);
        }

        return autoReplies;
    }

    private async Task SendAutoRepliesAsync(
        Guid tenantId,
        IReadOnlyCollection<AutoReplyCandidate> candidates,
        CancellationToken cancellationToken)
    {
        if (candidates.Count == 0) return;
        var settings = await dbContext.TenantAutoReplySettings.AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (settings is null || !settings.Enabled) return;

        foreach (var candidate in candidates)
        {
            var isQuote = !string.IsNullOrWhiteSpace(candidate.TextBody) &&
                string.Equals(candidate.TextBody.Trim(), settings.QuoteKeyword, StringComparison.OrdinalIgnoreCase);
            if (!isQuote && !candidate.IsNewConversation) continue;
            var body = isQuote ? settings.QuoteReplyText : settings.WelcomeReplyText;
            if (string.IsNullOrWhiteSpace(body)) continue;
            try
            {
                var result = await whatsAppSenderService.SendTextMessageAsync(tenantId, candidate.Phone, body, cancellationToken)
                    .ConfigureAwait(false);
                if (!result.Succeeded || string.IsNullOrWhiteSpace(result.MessageId))
                {
                    logger.LogWarning("Automatic reply failed for inbound message {InboundAt} with Meta error {ErrorCode}.", candidate.ReceivedAt, result.ErrorCode);
                    continue;
                }

                dbContext.OutboundInboxMessages.Add(new OutboundInboxMessage
                {
                    Id = Guid.NewGuid(), TenantId = tenantId, ContactId = candidate.ContactId,
                    MetaMessageId = result.MessageId, TextBody = body, SentAt = DateTimeOffset.UtcNow
                });
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Automatic reply failed for tenant {TenantId} and contact {ContactId}.", tenantId, candidate.ContactId);
            }
        }
    }

    private async Task<(Contact Contact, bool IsNewConversation)> GetOrCreateContactAsync(
        Guid tenantId,
        string fromPhone,
        DateTimeOffset receivedAt,
        CancellationToken cancellationToken)
    {
        var contact = await dbContext.Contacts
            .SingleOrDefaultAsync(contact => contact.Phone == fromPhone, cancellationToken)
            .ConfigureAwait(false);

        if (contact is null)
        {
            contact = new Contact
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Phone = fromPhone,
                Source = "whatsapp-inbound",
                TagsJson = "[]",
                LastInboundAt = receivedAt
            };

            dbContext.Contacts.Add(contact);
            return (contact, true);
        }

        var isNewConversation = contact.LastInboundAt is null || contact.LastInboundAt < receivedAt.AddHours(-24);
        if (contact.LastInboundAt is null || contact.LastInboundAt < receivedAt)
        {
            contact.LastInboundAt = receivedAt;
        }

        return (contact, isNewConversation);
    }

    private static bool ApplyRecipientStatus(
        CampaignRecipient recipient,
        WhatsAppWebhookStatus statusEvent,
        DateTimeOffset eventAt)
    {
        var status = statusEvent.Status?.Trim().ToLowerInvariant();
        var incoming = status switch
        {
            "sent" => CampaignRecipientStatus.Sent,
            "delivered" => CampaignRecipientStatus.Delivered,
            "read" => CampaignRecipientStatus.Read,
            "failed" => CampaignRecipientStatus.Failed,
            _ => (CampaignRecipientStatus?)null
        };
        if (incoming is null || (recipient.LastStatusEventAt is { } last && eventAt < last) ||
            (recipient.LastStatusEventAt == eventAt && StatusRank(incoming.Value) < StatusRank(recipient.Status)))
            return false;

        var originalStatus = recipient.Status;
        var originalSentAt = recipient.SentAt;
        var originalDeliveredAt = recipient.DeliveredAt;
        var originalReadAt = recipient.ReadAt;
        var originalFailedAt = recipient.FailedAt;
        var originalErrorCode = recipient.ErrorCode;
        var originalErrorTitle = recipient.ErrorTitle;
        var originalErrorDetails = recipient.ErrorDetails;

        switch (status?.Trim().ToLowerInvariant())
        {
            case "sent":
                recipient.Status = CampaignRecipientStatus.Sent;
                recipient.SentAt ??= eventAt;
                break;
            case "delivered":
                recipient.Status = CampaignRecipientStatus.Delivered;
                recipient.SentAt ??= eventAt;
                recipient.DeliveredAt ??= eventAt;
                break;
            case "read":
                recipient.Status = CampaignRecipientStatus.Read;
                recipient.SentAt ??= eventAt;
                recipient.DeliveredAt ??= eventAt;
                recipient.ReadAt ??= eventAt;
                break;
            case "failed":
                recipient.Status = CampaignRecipientStatus.Failed;
                recipient.FailedAt ??= eventAt;
                var error = statusEvent.Errors.FirstOrDefault();
                if (error is not null)
                {
                    recipient.ErrorCode = Limit(error.Code?.ToString(), 64) ?? recipient.ErrorCode;
                    recipient.ErrorTitle = Limit(error.Title, 512) ?? recipient.ErrorTitle;
                    var details = error.ErrorData is not null && error.ErrorData.TryGetValue("details", out var detail)
                        ? detail.ValueKind == JsonValueKind.String ? detail.GetString() : detail.ToString()
                        : null;
                    recipient.ErrorDetails = Limit(details ?? error.Message, 2048) ?? recipient.ErrorDetails;
                }
                break;
            default:
                return false;
        }

        recipient.LastStatusEventAt = eventAt;
        return recipient.Status != originalStatus ||
            recipient.SentAt != originalSentAt ||
            recipient.DeliveredAt != originalDeliveredAt ||
            recipient.ReadAt != originalReadAt ||
            recipient.FailedAt != originalFailedAt ||
            recipient.ErrorCode != originalErrorCode || recipient.ErrorTitle != originalErrorTitle || recipient.ErrorDetails != originalErrorDetails;
    }

    private static int StatusRank(CampaignRecipientStatus status) => status switch
    {
        CampaignRecipientStatus.Read => 4,
        CampaignRecipientStatus.Delivered => 3,
        CampaignRecipientStatus.Failed => 2,
        CampaignRecipientStatus.Sent => 1,
        _ => 0
    };

    private static string? Limit(string? value, int length) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= length ? value : value[..length];

    private static DateTimeOffset ParseMetaTimestamp(string? timestamp, DateTimeOffset fallback)
    {
        if (long.TryParse(timestamp, out var unixSeconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        }

        return fallback;
    }

    private static string NormalizePhone(string? phone) =>
        phone?.Trim() ?? string.Empty;

    private static string? ExtractTextBody(WhatsAppWebhookMessage message) =>
        message.Text?.Body ??
        message.Button?.Text ??
        message.Button?.Payload ??
        message.Interactive?.ButtonReply?.Title ??
        message.Interactive?.ButtonReply?.Id ??
        message.Interactive?.ListReply?.Title ??
        message.Interactive?.ListReply?.Id;

    private sealed record RecipientStatusChange(
        Guid TenantId,
        Guid CampaignId,
        Guid CampaignRecipientId,
        Guid ContactId,
        string? MetaMessageId,
        CampaignRecipientStatus Status,
        DateTimeOffset EventAt,
        DateTimeOffset? SentAt,
        DateTimeOffset? DeliveredAt,
        DateTimeOffset? ReadAt,
        DateTimeOffset? FailedAt);

    private sealed record AutoReplyCandidate(Guid ContactId, string Phone, string? TextBody, DateTimeOffset ReceivedAt, bool IsNewConversation);
}
