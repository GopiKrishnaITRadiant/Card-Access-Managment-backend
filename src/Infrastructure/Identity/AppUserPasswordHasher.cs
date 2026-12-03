using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CardAccessManagement.Infrastructure.Identity;

public sealed class AppUserPasswordHasher(
    IPasswordHasher<AppUser> passwordHasher) : IPasswordHasher
{
    public string HashPassword(AppUser user, string password)
    {
        return passwordHasher.HashPassword(user, password);
    }

    public PasswordVerificationStatus VerifyPassword(
        AppUser user,
        string hashedPassword,
        string providedPassword)
    {
        var result = passwordHasher.VerifyHashedPassword(user, hashedPassword, providedPassword);

        return result switch
        {
            PasswordVerificationResult.Success => PasswordVerificationStatus.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationStatus.SuccessRehashNeeded,
            _ => PasswordVerificationStatus.Failed,
        };
    }
}
