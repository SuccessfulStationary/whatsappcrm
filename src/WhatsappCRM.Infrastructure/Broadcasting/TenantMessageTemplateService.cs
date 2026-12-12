using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Infrastructure.WhatsApp;
using WhatsappCRM.Modules.Broadcasting.Templates;
using WhatsappCRM.SharedKernel.Tenancy;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class TenantMessageTemplateService(
    WhatsappCrmDbContext dbContext,
    IWritableTenantContext tenantContext,
    IWhatsAppTenantConfigResolver configResolver,
    IWhatsAppApiClient graphClient)
{
    public async Task<IReadOnlyCollection<TenantMessageTemplateDto>> SyncAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("A valid tenant ID is required.", nameof(tenantId));
        tenantContext.SetTenantId(tenantId);
        if (!await dbContext.Tenants.AsNoTracking().AnyAsync(t => t.Id == tenantId, cancellationToken).ConfigureAwait(false))
            throw new UnknownTenantException(tenantId);

        var remote = await graphClient.GetMessageTemplatesAsync(configResolver.GetTenantConfig(tenantId), cancellationToken).ConfigureAwait(false);
        var existing = await dbContext.MessageTemplates.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var item in remote)
        {
            var row = existing.SingleOrDefault(t => t.MetaTemplateName == item.Name && t.LanguageCode == item.Language);
            if (row is null)
            {
                row = new MessageTemplate { Id = Guid.NewGuid(), TenantId = tenantId, MetaTemplateName = item.Name, LanguageCode = item.Language };
                dbContext.MessageTemplates.Add(row);
                existing.Add(row);
            }
            row.MetaTemplateId = item.Id;
            row.ApprovalStatus = item.Status;
            row.Category = Enum.TryParse<MessageTemplateCategory>(item.Category, true, out var category) ? category : MessageTemplateCategory.Marketing;
            row.ComponentsJson = item.Components.GetRawText();
            row.VariableSchemaJson = "{}";
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return remote.Select(item => new TenantMessageTemplateDto(
            item.Id, item.Name, item.Language, item.Category, item.Status, item.Components.GetRawText())).ToList();
    }
}

public sealed record TenantMessageTemplateDto(string Id, string Name, string Language, string Category, string Status, string ComponentsJson);
