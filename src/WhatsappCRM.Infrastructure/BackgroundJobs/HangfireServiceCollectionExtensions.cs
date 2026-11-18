using Hangfire;
using Hangfire.PostgreSql;
using Hangfire.SqlServer;
using Microsoft.Extensions.DependencyInjection;

namespace WhatsappCRM.Infrastructure.BackgroundJobs;

public static class HangfireServiceCollectionExtensions
{
    public static IServiceCollection AddWhatsappCrmHangfire(
        this IServiceCollection services,
        string databaseProvider,
        string connectionString)
    {
        services.AddHangfire(configuration =>
        {
            configuration
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings();

            ConfigureStorage(configuration, databaseProvider, connectionString);
        });

        services.AddHangfireServer();

        return services;
    }

    private static void ConfigureStorage(
        IGlobalConfiguration configuration,
        string databaseProvider,
        string connectionString)
    {
        var provider = databaseProvider.Trim();
        switch (provider)
        {
            case "Postgres":
            case "PostgreSQL":
            case "Npgsql":
            case "postgres":
            case "postgresql":
            case "npgsql":
                configuration.UsePostgreSqlStorage(storage => storage.UseNpgsqlConnection(connectionString));
                break;

            case "SQL":
            case "MSSQL":
            case "SqlServer":
            case "SQL Server":
            case "sql":
            case "mssql":
            case "sqlserver":
            case "sql server":
                configuration.UseSqlServerStorage(connectionString);
                break;

            default:
                throw new InvalidOperationException($"Unsupported Hangfire database provider '{databaseProvider}'.");
        }
    }
}
