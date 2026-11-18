using Microsoft.EntityFrameworkCore;

namespace WhatsappCRM.Infrastructure.Persistence;

public static class WhatsappCrmDbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder UseWhatsappCrmDatabase(
        this DbContextOptionsBuilder optionsBuilder,
        string provider,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var migrationsAssembly = typeof(WhatsappCrmDbContextOptionsBuilderExtensions).Assembly.FullName;

        return NormalizeProvider(provider) switch
        {
            "postgresql" => optionsBuilder.UseNpgsql(
                connectionString,
                options => options.MigrationsAssembly(migrationsAssembly)),

            "sqlserver" => optionsBuilder.UseSqlServer(
                connectionString,
                options => options.MigrationsAssembly(migrationsAssembly)),

            _ => throw new InvalidOperationException(
                "Unsupported database provider. Use 'SqlServer' or 'PostgreSQL'.")
        };
    }

    internal static string NormalizeProvider(string? provider)
    {
        return provider?.Trim().ToLowerInvariant() switch
        {
            "postgres" or "postgresql" or "npgsql" => "postgresql",
            "sql" or "mssql" or "sqlserver" or "sql server" => "sqlserver",
            _ => string.Empty
        };
    }
}
