using System.IdentityModel.Tokens.Jwt;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WhatsappCRM.Infrastructure.Persistence;
using WhatsappCRM.Modules.Authentication;

namespace WhatsappCRM.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    WhatsappCrmDbContext db,
    IPasswordHasher<AuthUser> passwordHasher,
    IConfiguration configuration,
    ILogger<AuthController> logger) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Email.Trim().ToUpperInvariant();
        var user = await db.AuthUsers.SingleOrDefaultAsync(x => x.NormalizedUserName == normalizedName, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (user is null || !user.IsActive || (user.LockoutEnd is not null && user.LockoutEnd > now))
        {
            return Unauthorized(new { error = "Email or password is incorrect." });
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockoutEnd = now.AddMinutes(15);
                user.FailedLoginCount = 0;
            }
            await db.SaveChangesAsync(cancellationToken);
            return Unauthorized(new { error = "Email or password is incorrect." });
        }

        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = now;
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }
        await db.SaveChangesAsync(cancellationToken);

        var jwt = configuration.GetSection("Authentication:Jwt");
        var signingKey = jwt["SigningKey"] ?? throw new InvalidOperationException("Authentication JWT signing key is not configured.");
        var expires = now.AddMinutes(Math.Clamp(jwt.GetValue<int?>("LifetimeMinutes") ?? 30, 5, 120));
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.UserName),
            new(ClaimTypes.Name, user.UserName),
            new("pwd_change_required", user.MustChangePassword ? "true" : "false")
        };
        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256));

        return Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, user.MustChangePassword, user.UserName));
    }

    [Authorize(Policy = "PasswordChangeOnly")]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (request.NewPassword.Length < 12 || request.NewPassword.Length > 128 || request.NewPassword == request.CurrentPassword)
        {
            return BadRequest(new { error = "Choose a new password between 12 and 128 characters that differs from the current password." });
        }

        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var user = await db.AuthUsers.SingleOrDefaultAsync(x => x.Id == userId && x.IsActive, cancellationToken);
        if (user is null || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            return BadRequest(new { error = "Current password is incorrect." });
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Password changed for CRM user {UserId}.", user.Id);
        return NoContent();
    }
}

public sealed record LoginRequest([Required, EmailAddress, StringLength(256)] string Email, [Required, StringLength(128)] string Password);
public sealed record ChangePasswordRequest([Required] string CurrentPassword, [Required, StringLength(128, MinimumLength = 12)] string NewPassword);
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, bool MustChangePassword, string Email);
