using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class TenantAutoReplyService(WhatsappCrmDbContext dbContext, IWritableTenantContext tenantContext)
{
    public async Task<TenantAutoReplySettingsDto> GetAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("A valid tenant ID is required.", nameof(tenantId));
        tenantContext.SetTenantId(tenantId);
        if (!await dbContext.Tenants.AsNoTracking().AnyAsync(t => t.Id == tenantId, cancellationToken).ConfigureAwait(false))
            throw new UnknownTenantException(tenantId);
        var settings = await dbContext.TenantAutoReplySettings.AsNoTracking().SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        return settings is null
            ? new TenantAutoReplySettingsDto(false, "Hello! Thanks for contacting Successful. We’ll get back to you soon.", "QUOTE", "Please share the product you are interested in and your required quantity. Our team will send the latest price and order details.")
            : new TenantAutoReplySettingsDto(settings.Enabled, settings.WelcomeReplyText, settings.QuoteKeyword, settings.QuoteReplyText);
    }

    public async Task<TenantAutoReplySettingsDto> SaveAsync(Guid tenantId, TenantAutoReplySettingsDto request, CancellationToken cancellationToken)
    {
        tenantContext.SetTenantId(tenantId);
        if (tenantId == Guid.Empty) throw new ArgumentException("A valid tenant ID is required.", nameof(tenantId));
        if (!await dbContext.Tenants.AsNoTracking().AnyAsync(t => t.Id == tenantId, cancellationToken).ConfigureAwait(false))
            throw new UnknownTenantException(tenantId);
        if (request.WelcomeReplyText is null || request.QuoteReplyText is null || request.QuoteKeyword is null ||
            request.WelcomeReplyText.Length > 4096 || request.QuoteReplyText.Length > 4096 || request.QuoteKeyword.Length > 64)
            throw new ArgumentException("Auto-reply messages must be at most 4096 characters and the keyword at most 64 characters.");
        var settings = await dbContext.TenantAutoReplySettings.SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (settings is null)
        {
            settings = new TenantAutoReplySettings { TenantId = tenantId };
            dbContext.TenantAutoReplySettings.Add(settings);
        }
        settings.Enabled = request.Enabled;
        settings.WelcomeReplyText = request.WelcomeReplyText.Trim();
        settings.QuoteKeyword = string.IsNullOrWhiteSpace(request.QuoteKeyword) ? "QUOTE" : request.QuoteKeyword.Trim();
        settings.QuoteReplyText = request.QuoteReplyText.Trim();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new TenantAutoReplySettingsDto(settings.Enabled, settings.WelcomeReplyText, settings.QuoteKeyword, settings.QuoteReplyText);
    }
}

public sealed record TenantAutoReplySettingsDto(bool Enabled, string WelcomeReplyText, string QuoteKeyword, string QuoteReplyText);
