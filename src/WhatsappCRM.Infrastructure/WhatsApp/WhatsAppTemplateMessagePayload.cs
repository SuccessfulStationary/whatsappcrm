using System.Text.Json.Serialization;

namespace WhatsappCRM.Infrastructure.WhatsApp;

internal sealed class WhatsAppTemplateMessagePayload
{
    public WhatsAppTemplateMessagePayload(
        string toPhone,
        string templateName,
        string languageCode,
        List<TemplateComponent> components)
    {
        To = toPhone;
        Template = new WhatsAppTemplatePayload(templateName, languageCode, components);
    }

    [JsonPropertyName("messaging_product")]
    public string MessagingProduct => "whatsapp";

    [JsonPropertyName("recipient_type")]
    public string RecipientType => "individual";

    [JsonPropertyName("to")]
    public string To { get; }

    [JsonPropertyName("type")]
    public string Type => "template";

    [JsonPropertyName("template")]
    public WhatsAppTemplatePayload Template { get; }
}

internal sealed class WhatsAppTemplatePayload
{
    public WhatsAppTemplatePayload(
        string name,
        string languageCode,
        List<TemplateComponent> components)
    {
        Name = name;
        Language = new WhatsAppTemplateLanguage(languageCode);
        Components = components.Count == 0 ? null : components;
    }

    [JsonPropertyName("name")]
    public string Name { get; }

    [JsonPropertyName("language")]
    public WhatsAppTemplateLanguage Language { get; }

    [JsonPropertyName("components")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<TemplateComponent>? Components { get; }
}

internal sealed class WhatsAppTemplateLanguage(string code)
{
    [JsonPropertyName("code")]
    public string Code { get; } = code;
}
