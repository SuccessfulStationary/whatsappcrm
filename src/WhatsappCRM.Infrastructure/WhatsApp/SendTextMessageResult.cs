using System.Net;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public sealed record SendTextMessageResult(
    Guid TenantId,
    string ToPhone,
    bool Succeeded,
    HttpStatusCode StatusCode,
    string? MessageId,
    string? ErrorCode,
    string? ErrorMessage,
    string? FbTraceId);
