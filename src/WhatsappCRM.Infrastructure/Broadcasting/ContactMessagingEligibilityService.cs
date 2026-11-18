using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Contacts;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class ContactMessagingEligibilityService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext) : IContactMessagingEligibilityService
{
    public async Task EnsureCanSendToContactAsync(
        Guid tenantId,
        string toPhone,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        tenantContext.SetTenantId(tenantId);
        var normalizedPhone = ContactPhoneNumber.Normalize(toPhone);
        var contactStatus = await dbContext.Contacts
            .Where(contact => contact.Phone == normalizedPhone)
            .Select(contact => (OptInStatus?)contact.OptInStatus)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (contactStatus == OptInStatus.OptedOut)
        {
            throw new ContactOptedOutException(tenantId, normalizedPhone);
        }
    }
}
