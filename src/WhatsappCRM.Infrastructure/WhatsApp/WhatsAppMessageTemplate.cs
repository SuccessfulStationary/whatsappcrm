using System.Text.Json;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed record WhatsAppMessageTemplate(
    string Id,
    string Name,
    string Language,
    string Category,
    string Status,
    JsonElement Components);
