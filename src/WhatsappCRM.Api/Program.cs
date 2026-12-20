using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using WhatsappCRM.Api.Authentication;
using WhatsappCRM.Api.Admin;
using WhatsappCRM.Api.Hubs;
using WhatsappCRM.Api.Tenancy;
using WhatsappCRM.Infrastructure.BackgroundJobs;
using WhatsappCRM.Infrastructure.Broadcasting;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Infrastructure.WhatsApp;
using WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;
using WhatsappCRM.SharedKernel.Tenancy;

var builder = WebApplication.CreateBuilder(args);

AddTenantSecretConfiguration(builder);

builder.Services.AddControllers();
var corsAllowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("Spa", policy => policy
    .WithOrigins(corsAllowedOrigins)
    .WithMethods("GET", "POST", "PUT")
    .WithHeaders("Content-Type", "Authorization", "X-Tenant-Id")));
var jwtConfiguration = builder.Configuration.GetSection("Authentication:Jwt");
var jwtSigningKey = jwtConfiguration["SigningKey"];
if (string.IsNullOrWhiteSpace(jwtSigningKey) || Encoding.UTF8.GetByteCount(jwtSigningKey) < 32 ||
    string.IsNullOrWhiteSpace(jwtConfiguration["Issuer"]) || string.IsNullOrWhiteSpace(jwtConfiguration["Audience"]))
{
    throw new InvalidOperationException("Authentication JWT settings require an issuer, audience, and a signing key of at least 32 bytes in Key Vault or application settings.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtConfiguration["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtConfiguration["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.FindFirst("pwd_change_required")?.Value != "true")
        .Build();
    options.AddPolicy("PasswordChangeOnly", policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim("pwd_change_required", "true"));
});
builder.Services.AddScoped<IPasswordHasher<WhatsappCRM.Modules.Authentication.AuthUser>, PasswordHasher<WhatsappCRM.Modules.Authentication.AuthUser>>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "WhatsappCRM API",
        Version = "v1"
    });
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Description = "Enter a JWT access token from POST /api/auth/login.",
        Name = "Authorization",
        In = Microsoft.OpenApi.ParameterLocation.Header,
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(document => new Microsoft.OpenApi.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<HttpTenantContext>();
builder.Services.AddScoped<ITenantContext>(serviceProvider => serviceProvider.GetRequiredService<HttpTenantContext>());
builder.Services.AddScoped<IWritableTenantContext>(serviceProvider => serviceProvider.GetRequiredService<HttpTenantContext>());
builder.Services.AddWhatsAppGraphClient(builder.Configuration);
builder.Services.AddBroadcastCampaignJobs(builder.Configuration);
builder.Services.AddAdminTenantOnboarding(builder.Configuration);
builder.Services.AddSingleton<ICampaignStatusNotifier, SignalRCampaignStatusNotifier>();

var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString(databaseProvider)
    ?? builder.Configuration["Database:ConnectionString"]
    ?? throw new InvalidOperationException("Database connection string is not configured.");

builder.Services.AddDbContext<WhatsappCrmDbContext>(options =>
    options.UseWhatsappCrmDatabase(databaseProvider, connectionString));
builder.Services.AddWhatsappCrmHangfire(databaseProvider, connectionString);

var app = builder.Build();

await using (var migrationScope = app.Services.CreateAsyncScope())
{
    var dbContext = migrationScope.ServiceProvider.GetRequiredService<WhatsappCrmDbContext>();
    await dbContext.Database.MigrateAsync();
}

await AuthUserSeeder.SeedBootstrapUserAsync(app.Services, app.Configuration, app.Logger);

app.UseCors("Spa");
// Serve documentation before the fallback JWT policy. API endpoints remain protected below.
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "WhatsappCRM API v1"));
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "WhatsappCRM",
    architecture = "modular-monolith",
    modules = new[] { "tenancy", "broadcasting" }
})).AllowAnonymous();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.MapGet("/tenants/current", (ITenantContext tenantContext) =>
    tenantContext.TenantId == Guid.Empty
        ? Results.BadRequest(new { error = "Missing or invalid X-Tenant-Id header." })
        : Results.Ok(new { tenantContext.TenantId }));

app.MapGet("/database/provider", (WhatsappCrmDbContext dbContext) =>
    Results.Ok(new { provider = dbContext.Database.ProviderName }));

if (app.Environment.IsDevelopment())
{
    app.UseHangfireDashboard("/hangfire");
}

RegisterPhoneNumberHealthPolling(app);
app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<CampaignRetryWorker>(
    CampaignRetryWorker.RecurringJobId, worker => worker.RunDueAsync(), Cron.Minutely());

app.MapControllers();
app.MapHub<CampaignStatusHub>("/hubs/tenants/{tenantId:guid}/campaign-status");

app.Run();

static void AddTenantSecretConfiguration(WebApplicationBuilder builder)
{
    if (builder.Environment.IsDevelopment())
    {
        builder.Configuration.AddUserSecrets<Program>(optional: true, reloadOnChange: true);
    }

    var keyVaultUri = builder.Configuration["WhatsApp:KeyVault:VaultUri"];
    if (string.IsNullOrWhiteSpace(keyVaultUri))
    {
        if (builder.Environment.IsProduction())
        {
            throw new InvalidOperationException("Production requires 'WhatsApp:KeyVault:VaultUri' so per-tenant WhatsApp secrets can be loaded from Azure Key Vault.");
        }

        return;
    }

    var reloadMinutes = builder.Configuration.GetValue<int?>("AdminTenantOnboarding:KeyVaultConfigurationReloadMinutes") ?? 5;

    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential(),
        new AzureKeyVaultConfigurationOptions
        {
            ReloadInterval = TimeSpan.FromMinutes(Math.Max(1, reloadMinutes))
        });
}

static void RegisterPhoneNumberHealthPolling(WebApplication app)
{
    var options = app.Services.GetRequiredService<IOptionsMonitor<PhoneNumberHealthOptions>>().CurrentValue;
    var recurringJobManager = app.Services.GetRequiredService<IRecurringJobManager>();

    if (!options.Enabled)
    {
        recurringJobManager.RemoveIfExists(PhoneNumberHealthSyncService.RecurringJobId);
        return;
    }

    recurringJobManager.AddOrUpdate<IPhoneNumberHealthSyncService>(
        PhoneNumberHealthSyncService.RecurringJobId,
        service => service.SyncAllTenantsAsync(),
        options.CronExpression);
}
