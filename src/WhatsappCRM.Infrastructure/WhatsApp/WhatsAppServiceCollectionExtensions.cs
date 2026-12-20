using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;
using WhatsappCRM.Infrastructure.WhatsApp.Webhooks;

namespace WhatsappCRM.Infrastructure.WhatsApp;

public static class WhatsAppServiceCollectionExtensions
{
    public static IServiceCollection AddWhatsAppGraphClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<WhatsAppOptions>()
            .Bind(configuration.GetSection(WhatsAppOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(
                    string.IsNullOrWhiteSpace(options.GraphApiBaseUrl)
                        ? "https://graph.facebook.com"
                        : options.GraphApiBaseUrl,
                    UriKind.Absolute,
                    out _),
                $"{WhatsAppOptions.SectionName}:GraphApiBaseUrl must be an absolute URI.");

        services
            .AddOptions<PhoneNumberHealthOptions>()
            .Bind(configuration.GetSection(PhoneNumberHealthOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.CronExpression),
                $"{PhoneNumberHealthOptions.SectionName}:CronExpression is required.")
            .Validate(
                options => options.StaleAfterMinutes > 0,
                $"{PhoneNumberHealthOptions.SectionName}:StaleAfterMinutes must be greater than zero.");

        services.AddScoped<IWhatsAppTenantConfigResolver, WhatsAppTenantConfigResolver>();
        services.AddScoped<IWhatsAppSenderService, WhatsAppSenderService>();
        services.AddScoped<IPhoneNumberHealthSyncService, PhoneNumberHealthSyncService>();
        services.AddScoped<IPhoneNumberHealthQueryService, PhoneNumberHealthQueryService>();
        services.AddSingleton<IWhatsAppWebhookQueue, WhatsAppWebhookQueue>();
        services.AddSingleton<IWhatsAppWebhookVerifier, WhatsAppWebhookVerifier>();
        services.AddScoped<IWhatsAppWebhookProcessor, WhatsAppWebhookProcessor>();
        services.AddHostedService<WhatsAppWebhookBackgroundService>();

        services.AddHttpClient("WhatsAppNoRetry");

        services.AddHttpClient<IWhatsAppApiClient, WhatsAppApiClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptionsMonitor<WhatsAppOptions>>().CurrentValue;
            var graphApiBaseUrl = string.IsNullOrWhiteSpace(options.GraphApiBaseUrl)
                ? "https://graph.facebook.com"
                : options.GraphApiBaseUrl.Trim();

            httpClient.BaseAddress = new Uri($"{graphApiBaseUrl.TrimEnd('/')}/");
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        })
        .AddPolicyHandler(CreateRetryPolicy());

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> CreateRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(response => response.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
}
