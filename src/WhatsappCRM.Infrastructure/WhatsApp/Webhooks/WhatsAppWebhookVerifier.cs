using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public sealed class WhatsAppWebhookVerifier(
    IOptionsMonitor<WhatsAppOptions> options,
    ILogger<WhatsAppWebhookVerifier> logger) : IWhatsAppWebhookVerifier
{
    public bool TryVerifyHandshake(string? mode, string? verifyToken, out Guid tenantId)
    {
        tenantId = Guid.Empty;

        if (!string.Equals(mode, "subscribe", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(verifyToken))
        {
            return false;
        }

        var configuredTenants = options.CurrentValue.Tenants;
        foreach (var configuredTenant in configuredTenants)
        {
            if (!Guid.TryParse(configuredTenant.Key, out var configuredTenantId))
            {
                continue;
            }

            var configuredVerifyToken = configuredTenant.Value.WebhookVerifyToken;
            if (!string.IsNullOrWhiteSpace(configuredVerifyToken) &&
                TokensMatch(configuredVerifyToken, verifyToken))
            {
                tenantId = configuredTenantId;
                return true;
            }
        }

        var configuredTokenLengths = configuredTenants.Values
            .Select(tenant => tenant.WebhookVerifyToken)
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .Select(token => token.Trim().Length)
            .OrderBy(length => length)
            .ToArray();

        logger.LogWarning(
            "WhatsApp webhook token did not match. Loaded tenant configurations: {TenantCount}; configured verify tokens: {TokenCount}; configured token lengths: {TokenLengths}; supplied token length: {SuppliedTokenLength}.",
            configuredTenants.Count,
            configuredTokenLengths.Length,
            configuredTokenLengths,
            verifyToken?.Trim().Length ?? 0);

        return false;
    }

    public bool TryVerifySignature(string? signature, ReadOnlySpan<byte> requestBody)
    {
        var appSecret = options.CurrentValue.MetaAppSecret;
        if (string.IsNullOrWhiteSpace(appSecret) || string.IsNullOrWhiteSpace(signature) ||
            !signature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        byte[] supplied;
        try
        {
            supplied = Convert.FromHexString(signature[7..]);
        }
        catch (FormatException)
        {
            return false;
        }

        var secret = Encoding.UTF8.GetBytes(appSecret);
        var expected = HMACSHA256.HashData(secret, requestBody);
        return supplied.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(expected, supplied);
    }

    private static bool TokensMatch(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected.Trim());
        var providedBytes = Encoding.UTF8.GetBytes(provided.Trim());

        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
