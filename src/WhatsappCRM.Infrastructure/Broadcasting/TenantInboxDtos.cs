namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed record TenantInboxResult(
    Guid TenantId,
    DateTimeOffset GeneratedAt,
    DateTimeOffset WindowStartsAt,
    int ActiveContactCount,
    IReadOnlyCollection<TenantInboxContact> Contacts);

public sealed record TenantInboxContact(
    Guid ContactId,
    string Phone,
    DateTimeOffset LastInboundAt,
    DateTimeOffset WindowExpiresAt,
    IReadOnlyCollection<TenantInboxMessage> Messages);

public sealed record TenantInboxMessage(
    Guid Id,
    string MetaMessageId,
    string FromPhone,
    string Type,
    string? TextBody,
    DateTimeOffset ReceivedAt,
    string Direction);

public sealed record InboxReplyResult(
    Guid TenantId,
    Guid ContactId,
    string ToPhone,
    bool Succeeded,
    string? MessageId,
    string? ErrorCode,
    string? ErrorMessage,
    string? FbTraceId);
