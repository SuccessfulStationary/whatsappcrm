using System.Text.Json;
using Microsoft.Extensions.Logging;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed class WhatsAppSenderService(
    IWhatsAppTenantConfigResolver tenantConfigResolver,
    IWhatsAppApiClient whatsAppApiClient,
    ILogger<WhatsAppSenderService> logger) : IWhatsAppSenderService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<SendTemplateMessageResult> SendTemplateMessageAsync(
        Guid tenantId,
        string toPhone,
        string templateName,
        string languageCode,
        List<TemplateComponent> components) =>
        SendTemplateMessageAsync(tenantId, toPhone, templateName, languageCode, components, CancellationToken.None);

    public async Task<SendTemplateMessageResult> SendTemplateMessageAsync(
        Guid tenantId,
        string toPhone,
        string templateName,
        string languageCode,
        List<TemplateComponent> components,
        CancellationToken cancellationToken)
        => await SendTemplateCoreAsync(tenantId, toPhone, templateName, languageCode, components, false, cancellationToken).ConfigureAwait(false);

    public async Task<SendTemplateMessageResult> SendTemplateMessageOnceAsync(Guid tenantId, string toPhone, string templateName, string languageCode, List<TemplateComponent> components, CancellationToken cancellationToken = default)
        => await SendTemplateCoreAsync(tenantId, toPhone, templateName, languageCode, components, true, cancellationToken).ConfigureAwait(false);

    private async Task<SendTemplateMessageResult> SendTemplateCoreAsync(Guid tenantId, string toPhone, string templateName, string languageCode, List<TemplateComponent> components, bool sendOnce, CancellationToken cancellationToken)
    {
        ValidateInputs(tenantId, toPhone, templateName, languageCode, components);

        var normalizedPhone = ContactPhoneNumber.Normalize(toPhone);
        var tenantConfig = tenantConfigResolver.GetTenantConfig(tenantId);
        var payload = new WhatsAppTemplateMessagePayload(
            normalizedPhone,
            templateName.Trim(),
            languageCode.Trim(),
            components);

        using var logScope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["TenantId"] = tenantId,
            ["WhatsAppTemplateName"] = templateName.Trim(),
            ["WhatsAppLanguageCode"] = languageCode.Trim()
        });

        logger.LogInformation(
            "Sending WhatsApp template message to {ToPhoneMasked} with {ComponentCount} components.",
            MaskPhone(normalizedPhone),
            components.Count);

        using var response = await (sendOnce
            ? whatsAppApiClient.SendMessageOnceAsync(tenantConfig, payload, cancellationToken)
            : whatsAppApiClient.SendMessageAsync(tenantConfig, payload, cancellationToken)).ConfigureAwait(false);

        var responseBody = await response.Content
            .ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);

        var messageId = TryGetMessageId(responseBody);
        var error = response.IsSuccessStatusCode ? null : TryGetError(responseBody);

        if (response.IsSuccessStatusCode)
        {
            logger.LogInformation(
                "WhatsApp template message accepted with status {StatusCode} and Meta message ID {MetaMessageId}.",
                (int)response.StatusCode,
                messageId);
        }
        else
        {
            logger.LogWarning(
                "WhatsApp template message failed with status {StatusCode}, Meta error code {MetaErrorCode}, trace {FbTraceId}.",
                (int)response.StatusCode,
                error?.Code,
                error?.FbTraceId);
        }

        return new SendTemplateMessageResult(
            tenantId,
            normalizedPhone,
            templateName.Trim(),
            languageCode.Trim(),
            response.IsSuccessStatusCode,
            response.StatusCode,
            messageId,
            error?.Code?.ToString(),
            error?.Message,
            error?.FbTraceId);
    }

    public async Task<SendTextMessageResult> SendTextMessageAsync(
        Guid tenantId,
        string toPhone,
        string message,
        CancellationToken cancellationToken = default)
    {
        ValidateTextInputs(tenantId, toPhone, message);

        var normalizedPhone = ContactPhoneNumber.Normalize(toPhone);
        var tenantConfig = tenantConfigResolver.GetTenantConfig(tenantId);
        var payload = new WhatsAppTextMessagePayload(normalizedPhone, message.Trim());

        using var logScope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["TenantId"] = tenantId,
            ["WhatsAppMessageType"] = "text"
        });

        logger.LogInformation(
            "Sending free-form WhatsApp text message to {ToPhoneMasked}.",
            MaskPhone(normalizedPhone));

        using var response = await whatsAppApiClient
            .SendMessageAsync(tenantConfig, payload, cancellationToken)
            .ConfigureAwait(false);

        var responseBody = await response.Content
            .ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);

        var messageId = TryGetMessageId(responseBody);
        var error = response.IsSuccessStatusCode ? null : TryGetError(responseBody);

        if (response.IsSuccessStatusCode)
        {
            logger.LogInformation(
                "Free-form WhatsApp text message accepted with status {StatusCode} and Meta message ID {MetaMessageId}.",
                (int)response.StatusCode,
                messageId);
        }
        else
        {
            logger.LogWarning(
                "Free-form WhatsApp text message failed with status {StatusCode}, Meta error code {MetaErrorCode}, trace {FbTraceId}.",
                (int)response.StatusCode,
                error?.Code,
                error?.FbTraceId);
        }

        return new SendTextMessageResult(
            tenantId,
            normalizedPhone,
            response.IsSuccessStatusCode,
            response.StatusCode,
            messageId,
            error?.Code?.ToString(),
            error?.Message,
            error?.FbTraceId);
    }

    private static void ValidateInputs(
        Guid tenantId,
        string toPhone,
        string templateName,
        string languageCode,
        List<TemplateComponent> components)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(toPhone))
        {
            throw new ArgumentException("Recipient phone number is required.", nameof(toPhone));
        }

        if (string.IsNullOrWhiteSpace(templateName))
        {
            throw new ArgumentException("Template name is required.", nameof(templateName));
        }

        if (string.IsNullOrWhiteSpace(languageCode))
        {
            throw new ArgumentException("Language code is required.", nameof(languageCode));
        }

        ArgumentNullException.ThrowIfNull(components);
    }

    private static void ValidateTextInputs(
        Guid tenantId,
        string toPhone,
        string message)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(toPhone))
        {
            throw new ArgumentException("Recipient phone number is required.", nameof(toPhone));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message is required.", nameof(message));
        }

        if (message.Trim().Length > 4096)
        {
            throw new ArgumentException("Message cannot exceed 4096 characters.", nameof(message));
        }
    }

    private static string? TryGetMessageId(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            var response = JsonSerializer.Deserialize<WhatsAppSendMessageResponse>(responseBody, JsonOptions);
            return response?.MessageId ?? response?.Messages.FirstOrDefault()?.Id;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static WhatsAppError? TryGetError(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<WhatsAppErrorResponse>(responseBody, JsonOptions)?.Error;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string MaskPhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length <= 4)
        {
            return "****";
        }

        return $"****{digits[^4..]}";
    }
}
