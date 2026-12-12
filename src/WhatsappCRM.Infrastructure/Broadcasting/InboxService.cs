using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Infrastructure.WhatsApp;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.Modules.Broadcasting.InboundMessages;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class InboxService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    IWhatsAppSenderService whatsAppSenderService,
    ILogger<InboxService> logger) : IInboxService
{
    private static readonly TimeSpan CustomerServiceWindow = TimeSpan.FromHours(24);

    public async Task<TenantInboxResult> GetActiveInboxAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantId(tenantId);
        tenantContext.SetTenantId(tenantId);
        await EnsureTenantExistsAsync(tenantId, cancellationToken).ConfigureAwait(false);

        var generatedAt = DateTimeOffset.UtcNow;
        var windowStartsAt = generatedAt.Subtract(CustomerServiceWindow);

        var contacts = await dbContext.Contacts
            .AsNoTracking()
            .Where(contact => contact.LastInboundAt >= windowStartsAt)
            .OrderByDescending(contact => contact.LastInboundAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var contactIds = contacts.Select(contact => contact.Id).ToHashSet();
        var inboundMessages = contactIds.Count == 0
            ? []
            : await dbContext.InboundMessages
                .AsNoTracking()
                .Where(message => contactIds.Contains(message.ContactId) && message.ReceivedAt >= windowStartsAt)
                .OrderBy(message => message.ReceivedAt)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        var outboundMessages = contactIds.Count == 0
            ? []
            : await dbContext.OutboundInboxMessages
                .AsNoTracking()
                .Where(message => contactIds.Contains(message.ContactId) && message.SentAt >= windowStartsAt)
                .OrderBy(message => message.SentAt)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        var phoneByContactId = contacts.ToDictionary(contact => contact.Id, contact => contact.Phone);
        var messagesByContact = inboundMessages
            .Select(message => (message.ContactId, InboxMessage: new TenantInboxMessage(
                message.Id,
                message.MetaMessageId,
                message.FromPhone,
                message.Type,
                message.TextBody,
                message.ReceivedAt,
                "inbound")))
            .Concat(outboundMessages.Select(message => (message.ContactId, InboxMessage: new TenantInboxMessage(
                message.Id,
                message.MetaMessageId ?? string.Empty,
                phoneByContactId[message.ContactId],
                "text",
                message.TextBody,
                message.SentAt,
                "outbound"))))
            .GroupBy(message => message.ContactId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(message => message.InboxMessage)
                    .OrderBy(message => message.ReceivedAt)
                    .ToList());

        var groupedContacts = contacts
            .Select(contact =>
            {
                var lastInboundAt = contact.LastInboundAt!.Value;
                var contactMessages = messagesByContact.TryGetValue(contact.Id, out var groupedMessages)
                    ? groupedMessages
                    : [];

                return new TenantInboxContact(
                    contact.Id,
                    contact.Phone,
                    lastInboundAt,
                    lastInboundAt.Add(CustomerServiceWindow),
                    contactMessages);
            })
            .ToList();

        return new TenantInboxResult(
            tenantId,
            generatedAt,
            windowStartsAt,
            groupedContacts.Count,
            groupedContacts);
    }

    public async Task<InboxReplyResult> ReplyAsync(
        Guid tenantId,
        Guid contactId,
        string message,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantId(tenantId);
        if (contactId == Guid.Empty)
        {
            throw new ArgumentException("ContactId cannot be empty.", nameof(contactId));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Reply message is required.", nameof(message));
        }

        tenantContext.SetTenantId(tenantId);
        await EnsureTenantExistsAsync(tenantId, cancellationToken).ConfigureAwait(false);

        var contact = await dbContext.Contacts
            .AsNoTracking()
            .SingleOrDefaultAsync(contact => contact.Id == contactId, cancellationToken)
            .ConfigureAwait(false);

        if (contact is null)
        {
            throw new InboxContactNotFoundException(tenantId, contactId);
        }

        if (contact.OptInStatus == OptInStatus.OptedOut)
        {
            throw new ContactOptedOutException(tenantId, contact.Phone);
        }

        var now = DateTimeOffset.UtcNow;
        var windowStartsAt = now.Subtract(CustomerServiceWindow);
        if (contact.LastInboundAt is null || contact.LastInboundAt < windowStartsAt)
        {
            throw new InboxReplyWindowExpiredException(tenantId, contactId);
        }

        using var logScope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["TenantId"] = tenantId,
            ["ContactId"] = contactId
        });

        logger.LogInformation("Sending free-form WhatsApp inbox reply.");

        var result = await whatsAppSenderService
            .SendTextMessageAsync(tenantId, contact.Phone, message.Trim(), cancellationToken)
            .ConfigureAwait(false);

        if (result.Succeeded)
        {
            dbContext.OutboundInboxMessages.Add(new OutboundInboxMessage
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ContactId = contactId,
                MetaMessageId = result.MessageId,
                TextBody = message.Trim(),
                SentAt = DateTimeOffset.UtcNow
            });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return new InboxReplyResult(
            tenantId,
            contactId,
            contact.Phone,
            result.Succeeded,
            result.MessageId,
            result.ErrorCode,
            result.ErrorMessage,
            result.FbTraceId);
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
