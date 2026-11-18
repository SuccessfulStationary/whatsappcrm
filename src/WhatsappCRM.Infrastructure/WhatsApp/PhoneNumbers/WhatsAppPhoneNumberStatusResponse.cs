using System.Text.Json.Serialization;

namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

internal sealed class WhatsAppPhoneNumberStatusResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("quality_rating")]
    public string? QualityRating { get; set; }

    [JsonPropertyName("whatsapp_business_manager_messaging_limit")]
    public string? WhatsAppBusinessManagerMessagingLimit { get; set; }

    [JsonPropertyName("messaging_limit_tier")]
    public string? MessagingLimitTier { get; set; }
}
