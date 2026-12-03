using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Auth.Common;

public interface IAuthSessionService
{
    Task<AuthResponse> IssueSessionAsync(
        AppUser user,
        AuthProvider authProvider,
        Guid? familyId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    AuthUserDto MapUser(AppUser user);
}

public sealed class AuthSessionService(
    IApplicationDbContext context,
    ITokenService tokenService,
    TimeProvider timeProvider) : IAuthSessionService
{
    public async Task<AuthResponse> IssueSessionAsync(
        AppUser user,
        AuthProvider authProvider,
        Guid? familyId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();
        var accessToken = tokenService.GenerateAccessToken(user, authProvider);
        var refreshToken = tokenService.GenerateRefreshToken();

        var tokenEntity = new RefreshToken
        {
            AppUserId = user.Id,
            FamilyId = familyId ?? Guid.NewGuid(),
            TokenHash = refreshToken.TokenHash,
            AuthProvider = authProvider,
            ExpiresAt = refreshToken.ExpiresAt,
            CreatedByIp = Truncate(ipAddress, 64),
            UserAgent = Truncate(userAgent, 512),
        };

        user.LastLoginAt = utcNow;
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;

        await context.RefreshTokens.AddAsync(tokenEntity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken.RawToken,
            refreshToken.ExpiresAt,
            "Bearer",
            MapUser(user));
    }

    public AuthUserDto MapUser(AppUser user) => new(
        user.Id,
        user.Email,
        user.DisplayName,
        user.Role.ToString(),
        user.EmployeeId,
        user.TeamId,
        user.IsLocalUser,
        user.IsEntraUser,
        user.IsEmailVerified,
        user.LastLoginAt);

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
