using Microsoft.AspNetCore.Mvc;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/tenants/{tenantId:guid}/auto-reply")]
public sealed class TenantAutoReplyController(TenantAutoReplyService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid tenantId, CancellationToken cancellationToken)
    {
        try { return Ok(await service.GetAsync(tenantId, cancellationToken).ConfigureAwait(false)); }
        catch (UnknownTenantException exception) { return NotFound(new { error = exception.Message }); }
    }

    [HttpPut]
    public async Task<IActionResult> Save(Guid tenantId, [FromBody] TenantAutoReplySettingsDto settings, CancellationToken cancellationToken)
    {
        try { return Ok(await service.SaveAsync(tenantId, settings, cancellationToken).ConfigureAwait(false)); }
        catch (ArgumentException exception) { return BadRequest(new { error = exception.Message }); }
        catch (UnknownTenantException exception) { return NotFound(new { error = exception.Message }); }
    }
}
