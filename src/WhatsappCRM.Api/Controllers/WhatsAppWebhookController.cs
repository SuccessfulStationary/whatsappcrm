using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController(
    IWhatsAppWebhookVerifier webhookVerifier,
    IWhatsAppWebhookQueue webhookQueue,
    ILogger<WhatsAppWebhookController> logger) : ControllerBase
{
    [HttpGet]
    public IActionResult VerifyHandshake(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (webhookVerifier.TryVerifyHandshake(mode, verifyToken, out var tenantId))
        {
            using var scope = logger.BeginScope(new Dictionary<string, object?>
            {
                ["TenantId"] = tenantId
            });

            logger.LogInformation("Verified WhatsApp webhook handshake.");
            return Content(challenge ?? string.Empty, "text/plain", Encoding.UTF8);
        }

        logger.LogWarning("Rejected WhatsApp webhook handshake for mode {WebhookMode}.", mode);
        // This public webhook handshake isn't authenticated by an ASP.NET auth scheme.
        // Forbid() requires a configured forbid scheme and otherwise throws while executing
        // the result, which turns an invalid verify token into HTTP 500.
        return StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost]
    public async Task<IActionResult> ReceiveWebhook(CancellationToken cancellationToken)
    {
        await using var bodyBuffer = new MemoryStream();
        await Request.Body.CopyToAsync(bodyBuffer, cancellationToken);
        var body = bodyBuffer.ToArray();

        if (!webhookVerifier.TryVerifySignature(Request.Headers["X-Hub-Signature-256"], body))
        {
            logger.LogWarning("Rejected WhatsApp webhook with an invalid or unconfigured Meta signature.");
            return Unauthorized();
        }

        var payload = JsonSerializer.Deserialize<WhatsAppWebhookPayload>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (payload is null)
        {
            return BadRequest();
        }

        await webhookQueue.QueueAsync(
            new QueuedWhatsAppWebhook(payload, DateTimeOffset.UtcNow),
            cancellationToken);

        logger.LogInformation(
            "Queued WhatsApp webhook payload with {EntryCount} entries.",
            payload.Entry.Count);

        return Ok();
    }
}
