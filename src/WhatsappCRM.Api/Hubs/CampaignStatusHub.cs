using Microsoft.AspNetCore.SignalR;
using WhatsappCRM.Infrastructure.Broadcasting;

namespace WhatsappCRM.Api.Hubs;

public sealed class CampaignStatusHub(
    ICampaignStatusQueryService campaignStatusQueryService,
    ILogger<CampaignStatusHub> logger) : Hub
{
    public const string RecipientStatusChangedEvent = "CampaignRecipientStatusChanged";
    public const string CampaignStatusSnapshotEvent = "CampaignStatusSnapshot";

    public override async Task OnConnectedAsync()
    {
        if (!TryGetTenantId(out var tenantId))
        {
            Context.Abort();
            return;
        }

        logger.LogInformation(
            "SignalR client {ConnectionId} connected to campaign status hub for tenant {TenantId}.",
            Context.ConnectionId,
            tenantId);

        await base.OnConnectedAsync().ConfigureAwait(false);
    }

    public async Task SubscribeToCampaign(Guid campaignId)
    {
        var tenantId = GetTenantIdOrThrow();
        var status = await campaignStatusQueryService
            .GetStatusAsync(tenantId, campaignId, Context.ConnectionAborted)
            .ConfigureAwait(false);

        await Groups.AddToGroupAsync(Context.ConnectionId, CampaignGroup(tenantId, campaignId), Context.ConnectionAborted)
            .ConfigureAwait(false);

        await Clients.Caller
            .SendAsync(CampaignStatusSnapshotEvent, status, Context.ConnectionAborted)
            .ConfigureAwait(false);
    }

    public Task UnsubscribeFromCampaign(Guid campaignId)
    {
        var tenantId = GetTenantIdOrThrow();
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, CampaignGroup(tenantId, campaignId), Context.ConnectionAborted);
    }

    public static string CampaignGroup(Guid tenantId, Guid campaignId) =>
        $"tenant:{tenantId:N}:campaign:{campaignId:N}:status";

    private Guid GetTenantIdOrThrow()
    {
        if (TryGetTenantId(out var tenantId))
        {
            return tenantId;
        }

        throw new HubException("TenantId route value is missing or invalid.");
    }

    private bool TryGetTenantId(out Guid tenantId)
    {
        var routeValue = Context.GetHttpContext()?.Request.RouteValues["tenantId"]?.ToString();
        return Guid.TryParse(routeValue, out tenantId) && tenantId != Guid.Empty;
    }
}
