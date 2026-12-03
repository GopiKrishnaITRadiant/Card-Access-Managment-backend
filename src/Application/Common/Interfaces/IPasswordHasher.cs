using CardAccessManagement.Domain.Entities;

namespace CardAccessManagement.Application.Common.Interfaces;

public enum PasswordVerificationStatus
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}

public interface IPasswordHasher
{
    string HashPassword(AppUser user, string password);

    PasswordVerificationStatus VerifyPassword(
        AppUser user,
        string hashedPassword,
        string providedPassword);
}
