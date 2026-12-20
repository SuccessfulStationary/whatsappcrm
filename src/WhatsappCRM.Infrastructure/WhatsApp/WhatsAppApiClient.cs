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
    IOptionsMonitor<WhatsAppOptions> options,
    IHttpClientFactory clientFactory) : IWhatsAppApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Uri? BaseAddress => httpClient.BaseAddress;

    public async Task<IReadOnlyCollection<WhatsAppMessageTemplate>> GetMessageTemplatesAsync(
        WhatsAppTenantConfig tenantConfig,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tenantConfig);
        var fields = Uri.EscapeDataString("id,name,status,category,language,components");
        using var response = await SendAuthorizedAsync(
                HttpMethod.Get,
                tenantConfig,
                $"{tenantConfig.WabaId}/message_templates?fields={fields}&limit=100",
                cancellationToken)
            .ConfigureAwait(false);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Meta template lookup failed ({(int)response.StatusCode}): {TryReadMetaError(responseBody)}");
        }

        using var document = JsonDocument.Parse(responseBody);
        if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var templates = new List<WhatsAppMessageTemplate>();
        foreach (var item in data.EnumerateArray())
        {
            var id = ReadString(item, "id");
            var name = ReadString(item, "name");
            var language = ReadString(item, "language");
            if (id is null || name is null || language is null) continue;
            var components = item.TryGetProperty("components", out var element) ? element.Clone() : JsonDocument.Parse("[]").RootElement.Clone();
            templates.Add(new WhatsAppMessageTemplate(
                id,
                name,
                language,
                ReadString(item, "category") ?? "UNKNOWN",
                ReadString(item, "status") ?? "UNKNOWN",
                components));
        }

        return templates;
    }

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
        => await SendMessageCoreAsync(tenantConfig, payload, httpClient, cancellationToken).ConfigureAwait(false);

    public async Task<HttpResponseMessage> SendMessageOnceAsync<TPayload>(WhatsAppTenantConfig tenantConfig, TPayload payload, CancellationToken cancellationToken = default)
        where TPayload : notnull
        => await SendMessageCoreAsync(tenantConfig, payload, clientFactory.CreateClient("WhatsAppNoRetry"), cancellationToken).ConfigureAwait(false);

    private async Task<HttpResponseMessage> SendMessageCoreAsync<TPayload>(WhatsAppTenantConfig tenantConfig, TPayload payload, HttpClient client, CancellationToken cancellationToken) where TPayload : notnull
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

        return await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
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

    private static string? ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string TryReadMetaError(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("error").GetProperty("message").GetString() ?? "Meta rejected the request.";
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return "Meta rejected the request. Check the token permissions and WABA configuration.";
        }
    }
}
