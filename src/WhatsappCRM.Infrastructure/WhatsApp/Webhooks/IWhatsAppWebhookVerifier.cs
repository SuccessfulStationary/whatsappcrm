namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public interface IWhatsAppWebhookVerifier
{
    bool TryVerifyHandshake(string? mode, string? verifyToken, out Guid tenantId);
}
