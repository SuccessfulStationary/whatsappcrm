using System.Text.Json.Serialization;

namespace WhatsappCRM.Infrastructure.WhatsApp;

internal sealed class WhatsAppSendMessageResponse
{
    [JsonPropertyName("message_id")]
    public string? MessageId { get; set; }

    [JsonPropertyName("messages")]
    public List<WhatsAppMessageResponse> Messages { get; set; } = [];
}

internal sealed class WhatsAppMessageResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("message_status")]
    public string? MessageStatus { get; set; }
}

internal sealed class WhatsAppErrorResponse
{
    [JsonPropertyName("error")]
    public WhatsAppError? Error { get; set; }
}

internal sealed class WhatsAppError
{
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("code")]
    public int? Code { get; set; }

    [JsonPropertyName("error_subcode")]
    public int? ErrorSubcode { get; set; }

    [JsonPropertyName("fbtrace_id")]
    public string? FbTraceId { get; set; }
}
