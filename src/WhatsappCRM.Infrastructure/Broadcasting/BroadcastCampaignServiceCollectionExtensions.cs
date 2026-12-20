using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public static class BroadcastCampaignServiceCollectionExtensions
{
    public static IServiceCollection AddBroadcastCampaignJobs(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<BroadcastCampaignOptions>()
            .Bind(configuration.GetSection(BroadcastCampaignOptions.SectionName))
            .Validate(options => options.BatchSize > 0, $"{BroadcastCampaignOptions.SectionName}:BatchSize must be greater than zero.");

        services.AddScoped<IBroadcastCampaignService, BroadcastCampaignService>();
        services.AddScoped<IContactConsentService, ContactConsentService>();
        services.AddScoped<IContactMessagingEligibilityService, ContactMessagingEligibilityService>();
        services.AddScoped<IInboxService, InboxService>();
        services.AddScoped<ICampaignStatusQueryService, CampaignStatusQueryService>();
        services.AddScoped<TenantMessageTemplateService>();
        services.AddScoped<CampaignRetryWorker>();
        services.AddScoped<TenantAutoReplyService>();
        services.AddSingleton<IBroadcastCampaignJobScheduler, HangfireBroadcastCampaignJobScheduler>();
        services.TryAddSingleton<ICampaignStatusNotifier, NoopCampaignStatusNotifier>();

        return services;
    }
}
