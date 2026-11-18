using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class ContactConsentService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    ILogger<ContactConsentService> logger) : IContactConsentService
{
    public async Task<ContactConsentResult> RecordOptInAsync(
        Guid tenantId,
        string phone,
        DateTimeOffset timestamp,
        string source,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantId(tenantId);
        if (timestamp == default)
        {
            throw new ArgumentException("Opt-in timestamp is required.", nameof(timestamp));
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("Opt-in source is required.", nameof(source));
        }

        tenantContext.SetTenantId(tenantId);
        await EnsureTenantExistsAsync(tenantId, cancellationToken).ConfigureAwait(false);

        var normalizedPhone = ContactPhoneNumber.Normalize(phone);
        var contact = await dbContext.Contacts
            .SingleOrDefaultAsync(contact => contact.Phone == normalizedPhone, cancellationToken)
            .ConfigureAwait(false);

        if (contact?.OptInStatus == OptInStatus.OptedIn)
        {
            throw new DuplicateContactPhoneNumberException($"Contact '{normalizedPhone}' is already opted in for tenant '{tenantId}'.");
        }

        if (contact is null)
        {
            contact = new Contact
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Phone = normalizedPhone,
                TagsJson = "[]"
            };

            dbContext.Contacts.Add(contact);
        }

        contact.OptInStatus = OptInStatus.OptedIn;
        contact.OptInTimestamp = timestamp;
        contact.Source = source.Trim();
        contact.OptOutTimestamp = null;
        contact.OptOutSource = null;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation(
            "Recorded explicit opt-in for contact {PhoneMasked}.",
            MaskPhone(normalizedPhone));

        return ToResult(contact);
    }

    public async Task<ContactConsentResult> RecordOptOutAsync(
        Guid tenantId,
        string phone,
        DateTimeOffset? timestamp = null,
        string? source = null,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantId(tenantId);
        tenantContext.SetTenantId(tenantId);
        await EnsureTenantExistsAsync(tenantId, cancellationToken).ConfigureAwait(false);

        var normalizedPhone = ContactPhoneNumber.Normalize(phone);
        var contact = await dbContext.Contacts
            .SingleOrDefaultAsync(contact => contact.Phone == normalizedPhone, cancellationToken)
            .ConfigureAwait(false);

        if (contact is null)
        {
            contact = new Contact
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Phone = normalizedPhone,
                TagsJson = "[]"
            };

            dbContext.Contacts.Add(contact);
        }

        contact.OptInStatus = OptInStatus.OptedOut;
        contact.OptOutTimestamp = timestamp ?? DateTimeOffset.UtcNow;
        contact.OptOutSource = string.IsNullOrWhiteSpace(source) ? "api-opt-out" : source.Trim();

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation(
            "Recorded opt-out for contact {PhoneMasked}.",
            MaskPhone(normalizedPhone));

        return ToResult(contact);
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

    private static ContactConsentResult ToResult(Contact contact) =>
        new(
            contact.TenantId,
            contact.Id,
            contact.Phone,
            contact.OptInStatus.ToString(),
            contact.OptInTimestamp,
            contact.OptOutTimestamp,
            contact.Source,
            contact.OptOutSource);

    private static void ValidateTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }
    }

    private static string MaskPhone(string phone)
    {
        if (phone.Length <= 4)
        {
            return "****";
        }

        return $"****{phone[^4..]}";
    }
}
