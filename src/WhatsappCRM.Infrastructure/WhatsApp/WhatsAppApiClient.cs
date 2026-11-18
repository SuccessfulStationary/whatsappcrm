using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed class WhatsAppApiClient(
    HttpClient httpClient,
    IWhatsAppTenantConfigResolver tenantConfigResolver,
    IContactMessagingEligibilityService contactMessagingEligibilityService,
    IOptionsMonitor<WhatsAppOptions> options) : IWhatsAppApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Uri? BaseAddress => httpClient.BaseAddress;

    public Task<HttpResponseMessage> SendMessageAsync<TPayload>(
        TPayload payload,
        CancellationToken cancellationToken = default)
        where TPayload : notnull
    {
        return SendMessageAsync(
            tenantConfigResolver.GetCurrentTenantConfig(),
            payload,
            cancellationToken);
    }

    public async Task<HttpResponseMessage> SendMessageAsync<TPayload>(
        WhatsAppTenantConfig tenantConfig,
        TPayload payload,
        CancellationToken cancellationToken = default)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(tenantConfig);
        await EnsurePayloadRecipientCanReceiveMessageAsync(tenantConfig.TenantId, payload, cancellationToken)
            .ConfigureAwait(false);

        using var request = CreateAuthorizedRequest(
            HttpMethod.Post,
            tenantConfig,
            $"{tenantConfig.PhoneNumberId}/messages");
        request.Content = JsonContent.Create(payload);

        return await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsurePayloadRecipientCanReceiveMessageAsync<TPayload>(
        Guid tenantId,
        TPayload payload,
        CancellationToken cancellationToken)
        where TPayload : notnull
    {
        var toPhone = TryGetPayloadRecipient(payload);
        if (string.IsNullOrWhiteSpace(toPhone))
        {
            return;
        }

        await contactMessagingEligibilityService
            .EnsureCanSendToContactAsync(tenantId, toPhone, cancellationToken)
            .ConfigureAwait(false);
    }

    private static string? TryGetPayloadRecipient<TPayload>(TPayload payload)
        where TPayload : notnull
    {
        try
        {
            var element = JsonSerializer.SerializeToElement(payload, JsonOptions);
            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, "to", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.String)
                {
                    return property.Value.GetString();
                }
            }
        }
        catch (NotSupportedException)
        {
            return null;
        }

        return null;
    }

    public Task<HttpResponseMessage> GetMessageAsync(
        string metaMessageId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(metaMessageId))
        {
            throw new ArgumentException("Meta message ID is required.", nameof(metaMessageId));
        }

        return SendAuthorizedAsync(
            HttpMethod.Get,
            tenantConfigResolver.GetCurrentTenantConfig(),
            metaMessageId.Trim(),
            cancellationToken);
    }

    public Task<HttpResponseMessage> GetPhoneNumberStatusAsync(
        WhatsAppTenantConfig tenantConfig,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tenantConfig);

        var fields = Uri.EscapeDataString("id,quality_rating,whatsapp_business_manager_messaging_limit");
        return SendAuthorizedAsync(
            HttpMethod.Get,
            tenantConfig,
            $"{tenantConfig.PhoneNumberId}?fields={fields}",
            cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpMethod method,
        WhatsAppTenantConfig tenantConfig,
        string path,
        CancellationToken cancellationToken)
    {
        using var request = CreateAuthorizedRequest(method, tenantConfig, path);

        return await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        WhatsAppTenantConfig tenantConfig,
        string path)
    {
        var requestUri = new Uri(
            WhatsAppGraphEndpoint.BuildBaseAddress(options.CurrentValue.GraphApiBaseUrl, tenantConfig.GraphApiVersion),
            path);

        var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tenantConfig.PermanentAccessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        return request;
    }
}
