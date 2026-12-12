using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Authentication;

namespace WhatsappCRM.Api.Authentication;

public static class AuthUserSeeder
{
    public static async Task SeedBootstrapUserAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var bootstrapPassword = configuration["Authentication:BootstrapAdminPassword"];
        if (string.IsNullOrWhiteSpace(bootstrapPassword))
        {
            logger.LogWarning("No bootstrap admin password is configured; no initial CRM login was created.");
            return;
        }

        const string email = "info@successful.ind.in";
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WhatsappCrmDbContext>();
        if (await db.AuthUsers.AnyAsync(x => x.NormalizedUserName == email.ToUpperInvariant()))
        {
            return;
        }

        var user = new AuthUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        user.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AuthUser>>()
            .HashPassword(user, bootstrapPassword);
        db.AuthUsers.Add(user);
        await db.SaveChangesAsync();
        logger.LogInformation("Created the initial CRM administrator account {UserName}; password change is required at first sign-in.", email);
    }
}
