using System.ComponentModel.DataAnnotations;

namespace WhatsappCRM.Api.Admin;

public sealed class CreateAdminTenantRequest
{
    public Guid? TenantId { get; set; }

    [Required]
    [MaxLength(64)]
    public string? WabaId { get; set; }

    [Required]
    [MaxLength(64)]
    public string? PhoneNumberId { get; set; }

    [Required]
    [MaxLength(4096)]
    public string? PermanentAccessToken { get; set; }

    [MaxLength(256)]
    public string? WebhookVerifyToken { get; set; }

    [MaxLength(16)]
    public string? GraphApiVersion { get; set; }
}

public sealed record AdminTenantCreatedResult(
    Guid TenantId,
    string WabaId,
    string PhoneNumberId,
    string AccessTokenReference,
    string WabaIdSecretName,
    string PhoneNumberIdSecretName,
    string PermanentAccessTokenSecretName,
    string WebhookVerifyTokenSecretName,
    string GraphApiVersionSecretName,
    string GraphApiVersion,
    bool WebhookVerifyTokenGenerated,
    string? GeneratedWebhookVerifyToken);
