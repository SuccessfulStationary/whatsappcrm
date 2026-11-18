using System.Security.Cryptography;
using Azure;
using Azure.Core;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Infrastructure.WhatsApp;
using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Api.Admin;

public sealed class AdminTenantOnboardingService(
    WhatsappCrmDbContext dbContext,
    TokenCredential tokenCredential,
    IOptionsMonitor<WhatsAppOptions> whatsAppOptions,
    IOptionsMonitor<AdminTenantOnboardingOptions> onboardingOptions,
    ILogger<AdminTenantOnboardingService> logger) : IAdminTenantOnboardingService
{
    public async Task<AdminTenantCreatedResult> CreateTenantAsync(
        CreateAdminTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tenantId = request.TenantId.GetValueOrDefault(Guid.NewGuid());
        ValidateTenantId(tenantId);

        var wabaId = Required(request.WabaId, nameof(request.WabaId), 64);
        var phoneNumberId = Required(request.PhoneNumberId, nameof(request.PhoneNumberId), 64);
        var permanentAccessToken = Required(request.PermanentAccessToken, nameof(request.PermanentAccessToken), 4096);
        var graphApiVersion = NormalizeGraphApiVersion(
            string.IsNullOrWhiteSpace(request.GraphApiVersion)
                ? onboardingOptions.CurrentValue.DefaultGraphApiVersion
                : request.GraphApiVersion);
        var webhookVerifyTokenGenerated = string.IsNullOrWhiteSpace(request.WebhookVerifyToken);
        var webhookVerifyToken = webhookVerifyTokenGenerated
            ? GenerateWebhookVerifyToken()
            : Required(request.WebhookVerifyToken, nameof(request.WebhookVerifyToken), 256);

        var secretNames = BuildSecretNames(tenantId);

        await EnsureTenantDoesNotExistAsync(tenantId, wabaId, phoneNumberId, cancellationToken)
            .ConfigureAwait(false);

        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        var tenant = new Tenant
        {
            Id = tenantId,
            WabaId = wabaId,
            PhoneNumberId = phoneNumberId,
            AccessTokenReference = secretNames.PermanentAccessToken,
            MessagingTier = MessagingTier.Unknown
        };

        dbContext.Tenants.Add(tenant);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await StoreTenantSecretsAsync(
                tenantId,
                secretNames,
                wabaId,
                phoneNumberId,
                permanentAccessToken,
                webhookVerifyToken,
                graphApiVersion,
                cancellationToken)
            .ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation(
            "Created tenant {TenantId} for WABA {WabaId} and phone number ID {PhoneNumberId}.",
            tenantId,
            wabaId,
            phoneNumberId);

        return new AdminTenantCreatedResult(
            tenantId,
            wabaId,
            phoneNumberId,
            secretNames.PermanentAccessToken,
            secretNames.WabaId,
            secretNames.PhoneNumberId,
            secretNames.PermanentAccessToken,
            secretNames.WebhookVerifyToken,
            secretNames.GraphApiVersion,
            graphApiVersion,
            webhookVerifyTokenGenerated,
            webhookVerifyTokenGenerated ? webhookVerifyToken : null);
    }

    private async Task EnsureTenantDoesNotExistAsync(
        Guid tenantId,
        string wabaId,
        string phoneNumberId,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Tenants
            .AsNoTracking()
            .Where(tenant =>
                tenant.Id == tenantId ||
                tenant.WabaId == wabaId ||
                tenant.PhoneNumberId == phoneNumberId)
            .Select(tenant => new
            {
                tenant.Id,
                tenant.WabaId,
                tenant.PhoneNumberId
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            return;
        }

        if (existing.Id == tenantId)
        {
            throw new DuplicateAdminTenantException($"Tenant '{tenantId}' already exists.");
        }

        if (string.Equals(existing.WabaId, wabaId, StringComparison.Ordinal))
        {
            throw new DuplicateAdminTenantException($"WABA ID '{wabaId}' is already assigned to tenant '{existing.Id}'.");
        }

        throw new DuplicateAdminTenantException($"Phone number ID '{phoneNumberId}' is already assigned to tenant '{existing.Id}'.");
    }

    private async Task StoreTenantSecretsAsync(
        Guid tenantId,
        TenantSecretNames secretNames,
        string wabaId,
        string phoneNumberId,
        string permanentAccessToken,
        string webhookVerifyToken,
        string graphApiVersion,
        CancellationToken cancellationToken)
    {
        var secretClient = CreateSecretClient();

        try
        {
            await SetSecretAsync(secretClient, tenantId, secretNames.WabaId, wabaId, cancellationToken).ConfigureAwait(false);
            await SetSecretAsync(secretClient, tenantId, secretNames.PhoneNumberId, phoneNumberId, cancellationToken).ConfigureAwait(false);
            await SetSecretAsync(secretClient, tenantId, secretNames.PermanentAccessToken, permanentAccessToken, cancellationToken).ConfigureAwait(false);
            await SetSecretAsync(secretClient, tenantId, secretNames.WebhookVerifyToken, webhookVerifyToken, cancellationToken).ConfigureAwait(false);
            await SetSecretAsync(secretClient, tenantId, secretNames.GraphApiVersion, graphApiVersion, cancellationToken).ConfigureAwait(false);
        }
        catch (RequestFailedException exception)
        {
            throw new AdminTenantSecretStoreException(
                $"Key Vault rejected tenant secret storage with status {exception.Status}: {exception.Message}",
                exception);
        }
    }

    private SecretClient CreateSecretClient()
    {
        var vaultUri = whatsAppOptions.CurrentValue.KeyVault.VaultUri;
        if (string.IsNullOrWhiteSpace(vaultUri))
        {
            throw new AdminTenantKeyVaultNotConfiguredException();
        }

        return new SecretClient(new Uri(vaultUri), tokenCredential);
    }

    private static async Task SetSecretAsync(
        SecretClient secretClient,
        Guid tenantId,
        string name,
        string value,
        CancellationToken cancellationToken)
    {
        var secret = new KeyVaultSecret(name, value);
        secret.Properties.ContentType = "text/plain";
        secret.Properties.Tags["TenantId"] = tenantId.ToString("D");
        secret.Properties.Tags["Purpose"] = "whatsapp-admin-onboarding";

        await secretClient.SetSecretAsync(secret, cancellationToken).ConfigureAwait(false);
    }

    private TenantSecretNames BuildSecretNames(Guid tenantId)
    {
        var prefix = onboardingOptions.CurrentValue.KeyVaultSecretPrefix;
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new InvalidOperationException($"{AdminTenantOnboardingOptions.SectionName}:KeyVaultSecretPrefix is required.");
        }

        prefix = prefix.Trim();
        var tenantPrefix = $"{prefix}--Tenants--{tenantId:D}";

        return new TenantSecretNames(
            $"{tenantPrefix}--WabaId",
            $"{tenantPrefix}--PhoneNumberId",
            $"{tenantPrefix}--PermanentAccessToken",
            $"{tenantPrefix}--WebhookVerifyToken",
            $"{tenantPrefix}--GraphApiVersion");
    }

    private static string Required(string? value, string parameterName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{parameterName} is required.", parameterName);
        }

        value = value.Trim();
        if (value.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return value;
    }

    private static void ValidateTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }
    }

    private static string NormalizeGraphApiVersion(string? graphApiVersion)
    {
        var version = Required(graphApiVersion, nameof(graphApiVersion), 16);
        if (version.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            version = version[1..];
        }

        var segments = version.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length is 0 or > 2 || segments.Any(segment => segment.Any(character => !char.IsDigit(character))))
        {
            throw new ArgumentException($"Graph API version '{graphApiVersion}' must look like '25.0' or 'v25.0'.", nameof(graphApiVersion));
        }

        return version;
    }

    private static string GenerateWebhookVerifyToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private sealed record TenantSecretNames(
        string WabaId,
        string PhoneNumberId,
        string PermanentAccessToken,
        string WebhookVerifyToken,
        string GraphApiVersion);
}
