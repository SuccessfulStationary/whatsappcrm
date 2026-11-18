using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WhatsappCRM.Infrastructure.Persistence;

public sealed class WhatsappCrmDbContextFactory : IDesignTimeDbContextFactory<WhatsappCrmDbContext>
{
    public WhatsappCrmDbContext CreateDbContext(string[] args)
    {
        var provider = ReadArgument(args, "--provider")
            ?? Environment.GetEnvironmentVariable("WHATSAPPCRM_DATABASE_PROVIDER")
            ?? "SqlServer";

        var connectionString = ReadArgument(args, "--connection")
            ?? Environment.GetEnvironmentVariable("WHATSAPPCRM_CONNECTION_STRING")
            ?? GetDefaultConnectionString(provider);

        var optionsBuilder = new DbContextOptionsBuilder<WhatsappCrmDbContext>();
        optionsBuilder.UseWhatsappCrmDatabase(provider, connectionString);

        return new WhatsappCrmDbContext(optionsBuilder.Options, new DesignTimeTenantContext());
    }

    private static string? ReadArgument(string[] args, string name)
    {
        for (var index = 0; index < args.Length - 1; index++)
        {
            if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[index + 1];
            }
        }

        return null;
    }

    private static string GetDefaultConnectionString(string provider)
    {
        return WhatsappCrmDbContextOptionsBuilderExtensions.NormalizeProvider(provider) switch
        {
            "postgresql" => "Host=localhost;Port=5432;Database=whatsappcrm;Username=postgres;Password=postgres",
            _ => "Server=localhost;Database=WhatsappCRM;Trusted_Connection=True;TrustServerCertificate=True"
        };
    }
}
