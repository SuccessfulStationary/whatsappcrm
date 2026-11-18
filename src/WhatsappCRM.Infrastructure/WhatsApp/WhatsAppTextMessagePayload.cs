using System.Text.Json.Serialization;

namespace WhatsappCRM.Infrastructure.WhatsApp;

internal sealed class WhatsAppTextMessagePayload
{
    public WhatsAppTextMessagePayload(string toPhone, string body)
    {
        To = toPhone;
        Text = new WhatsAppTextPayload(body);
    }

    [JsonPropertyName("messaging_product")]
    public string MessagingProduct => "whatsapp";

    [JsonPropertyName("recipient_type")]
    public string RecipientType => "individual";

    [JsonPropertyName("to")]
    public string To { get; }

    [JsonPropertyName("type")]
    public string Type => "text";

    [JsonPropertyName("text")]
    public WhatsAppTextPayload Text { get; }
}

internal sealed class WhatsAppTextPayload(string body)
{
    [JsonPropertyName("preview_url")]
    public bool PreviewUrl => false;

    [JsonPropertyName("body")]
    public string Body { get; } = body;
}
