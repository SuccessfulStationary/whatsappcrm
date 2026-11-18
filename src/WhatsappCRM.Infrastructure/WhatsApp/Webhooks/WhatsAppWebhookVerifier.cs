using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public sealed class WhatsAppWebhookVerifier(
    IOptionsMonitor<WhatsAppOptions> options) : IWhatsAppWebhookVerifier
{
    public bool TryVerifyHandshake(string? mode, string? verifyToken, out Guid tenantId)
    {
        tenantId = Guid.Empty;

        if (!string.Equals(mode, "subscribe", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(verifyToken))
        {
            return false;
        }

        foreach (var configuredTenant in options.CurrentValue.Tenants)
        {
            var configuredVerifyToken = configuredTenant.Value.WebhookVerifyToken;
            if (!string.IsNullOrWhiteSpace(configuredVerifyToken) &&
                TokensMatch(configuredVerifyToken, verifyToken))
            {
                tenantId = configuredTenant.Key;
                return true;
            }
        }

        return false;
    }

    private static bool TokensMatch(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected.Trim());
        var providedBytes = Encoding.UTF8.GetBytes(provided.Trim());

        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
