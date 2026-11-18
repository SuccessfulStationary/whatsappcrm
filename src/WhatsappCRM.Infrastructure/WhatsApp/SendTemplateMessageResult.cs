using System.Net;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed record SendTemplateMessageResult(
    Guid TenantId,
    string ToPhone,
    string TemplateName,
    string LanguageCode,
    bool Succeeded,
    HttpStatusCode StatusCode,
    string? MessageId,
    string? ErrorCode,
    string? ErrorMessage,
    string? FbTraceId);
