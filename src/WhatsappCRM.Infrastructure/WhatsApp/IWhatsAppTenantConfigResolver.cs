namespace WhatsappCRM.Infrastructure.WhatsApp;

public interface IWhatsAppTenantConfigResolver
{
    WhatsAppTenantConfig GetCurrentTenantConfig();

    WhatsAppTenantConfig GetTenantConfig(Guid tenantId);
}
