using System.Text.Json;
using System.Text.Json.Serialization;

namespace WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

public sealed class WhatsAppWebhookPayload
{
    [JsonPropertyName("object")]
    public string? Object { get; set; }

    [JsonPropertyName("entry")]
    public List<WhatsAppWebhookEntry> Entry { get; set; } = [];
}

public sealed class WhatsAppWebhookEntry
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("changes")]
    public List<WhatsAppWebhookChange> Changes { get; set; } = [];
}

public sealed class WhatsAppWebhookChange
{
    [JsonPropertyName("field")]
    public string? Field { get; set; }

    [JsonPropertyName("value")]
    public WhatsAppWebhookValue? Value { get; set; }
}

public sealed class WhatsAppWebhookValue
{
    [JsonPropertyName("messaging_product")]
    public string? MessagingProduct { get; set; }

    [JsonPropertyName("metadata")]
    public WhatsAppWebhookMetadata? Metadata { get; set; }

    [JsonPropertyName("contacts")]
    public List<WhatsAppWebhookContact> Contacts { get; set; } = [];

    [JsonPropertyName("statuses")]
    public List<WhatsAppWebhookStatus> Statuses { get; set; } = [];

    [JsonPropertyName("messages")]
    public List<WhatsAppWebhookMessage> Messages { get; set; } = [];
}

public sealed class WhatsAppWebhookMetadata
{
    [JsonPropertyName("display_phone_number")]
    public string? DisplayPhoneNumber { get; set; }

    [JsonPropertyName("phone_number_id")]
    public string? PhoneNumberId { get; set; }
}

public sealed class WhatsAppWebhookContact
{
    [JsonPropertyName("wa_id")]
    public string? WaId { get; set; }

    [JsonPropertyName("profile")]
    public WhatsAppWebhookProfile? Profile { get; set; }
}

public sealed class WhatsAppWebhookProfile
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public sealed class WhatsAppWebhookStatus
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    [JsonPropertyName("recipient_id")]
    public string? RecipientId { get; set; }

    [JsonPropertyName("conversation")]
    public WhatsAppWebhookConversation? Conversation { get; set; }

    [JsonPropertyName("pricing")]
    public WhatsAppWebhookPricing? Pricing { get; set; }

    [JsonPropertyName("errors")]
    public List<WhatsAppWebhookError> Errors { get; set; } = [];
}

public sealed class WhatsAppWebhookMessage
{
    [JsonPropertyName("from")]
    public string? From { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("text")]
    public WhatsAppWebhookText? Text { get; set; }

    [JsonPropertyName("button")]
    public WhatsAppWebhookButton? Button { get; set; }

    [JsonPropertyName("interactive")]
    public WhatsAppWebhookInteractive? Interactive { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}

public sealed class WhatsAppWebhookText
{
    [JsonPropertyName("body")]
    public string? Body { get; set; }
}

public sealed class WhatsAppWebhookButton
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("payload")]
    public string? Payload { get; set; }
}

public sealed class WhatsAppWebhookInteractive
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("button_reply")]
    public WhatsAppWebhookReply? ButtonReply { get; set; }

    [JsonPropertyName("list_reply")]
    public WhatsAppWebhookReply? ListReply { get; set; }
}

public sealed class WhatsAppWebhookReply
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

public sealed class WhatsAppWebhookConversation
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("expiration_timestamp")]
    public string? ExpirationTimestamp { get; set; }

    [JsonPropertyName("origin")]
    public WhatsAppWebhookConversationOrigin? Origin { get; set; }
}

public sealed class WhatsAppWebhookConversationOrigin
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

public sealed class WhatsAppWebhookPricing
{
    [JsonPropertyName("billable")]
    public bool? Billable { get; set; }

    [JsonPropertyName("pricing_model")]
    public string? PricingModel { get; set; }

    [JsonPropertyName("category")]
    public string? Category { get; set; }
}

public sealed class WhatsAppWebhookError
{
    [JsonPropertyName("code")]
    public int? Code { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("error_data")]
    public Dictionary<string, JsonElement>? ErrorData { get; set; }
}
