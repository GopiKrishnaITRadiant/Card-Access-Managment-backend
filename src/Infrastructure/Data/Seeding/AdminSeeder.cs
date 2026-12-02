using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using CardAccessManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CardAccessManagement.Infrastructure.Data.Seeding;

public sealed class BootstrapAdminSeeder(
    ApplicationDbContext context,
    IPasswordHasher<AppUser> passwordHasher,
    IConfiguration configuration,
    ILogger<BootstrapAdminSeeder> logger) : IMasterSeed
{
    public int Order => 20;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var email = configuration["BootstrapAdmin:Email"]?.Trim()??"gopi.krishna@itradiant.com";
        var displayName = configuration["BootstrapAdmin:DisplayName"]?.Trim()??"Gopi Krishna";
        var password = configuration["BootstrapAdmin:Password"]??"Admin@123";

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(displayName) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Set BootstrapAdmin:Email, BootstrapAdmin:DisplayName, and BootstrapAdmin:Password before running the admin seeder.");
        }

        var normalizedEmail = email.ToLowerInvariant();

        var alreadyExists = await context.AppUsers
            .AnyAsync(
                user => user.Email.ToLower() == normalizedEmail,
                ct);

        if (alreadyExists)
        {
            logger.LogInformation(
                "Bootstrap admin account already exists; no changes were made.");
            return;
        }

        var admin = new AppUser
        {
            Email = normalizedEmail,
            DisplayName = displayName,
            Role = AppUserRole.ITAdmin,
            IsActive = true,
            IsLocalUser = true,
            IsEntraUser = false,
            IsEmailVerified = false,
            FailedLoginAttempts = 0
        };

        admin.PasswordHash = passwordHasher.HashPassword(admin, password);

        context.AppUsers.Add(admin);
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Bootstrap IT admin account was created.");
    }
}