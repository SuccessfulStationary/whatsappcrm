using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/inbox")]
public sealed class TenantInboxController(
    IInboxService inboxService,
    ILogger<TenantInboxController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetInbox(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        try
        {
            var inbox = await inboxService
                .GetActiveInboxAsync(tenantId, cancellationToken)
                .ConfigureAwait(false);

            return Ok(inbox);
        }
        catch (UnknownTenantException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "Rejected inbox request for tenant {TenantId}.", tenantId);
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpPost("{contactId:guid}/reply")]
    public async Task<IActionResult> Reply(
        Guid tenantId,
        Guid contactId,
        [FromBody] InboxReplyRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await inboxService
                .ReplyAsync(tenantId, contactId, request.Message!, cancellationToken)
                .ConfigureAwait(false);

            return result.Succeeded
                ? Ok(result)
                : StatusCode(StatusCodes.Status502BadGateway, result);
        }
        catch (InboxContactNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (InboxReplyWindowExpiredException exception)
        {
            return ValidationProblem(nameof(request.Message), exception.Message);
        }
        catch (ContactOptedOutException exception)
        {
            return ValidationProblem(nameof(request.Message), exception.Message);
        }
        catch (UnknownTenantException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(
                exception,
                "Rejected inbox reply request for tenant {TenantId}, contact {ContactId}.",
                tenantId,
                contactId);
            return BadRequest(new { error = exception.Message });
        }
    }

    private ActionResult ValidationProblem(string key, string error)
    {
        ModelState.AddModelError(key, error);
        return ValidationProblem(ModelState);
    }
}

public sealed class InboxReplyRequest
{
    [Required]
    [MaxLength(4096)]
    public string? Message { get; set; }
}
