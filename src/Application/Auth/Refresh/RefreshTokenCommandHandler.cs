using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Auth.Refresh;

public sealed class RefreshTokenCommandHandler(
    IApplicationDbContext context,
    IValidator<RefreshTokenCommand> validator,
    ITokenService tokenService,
    IAuthSessionService sessionService,
    TimeProvider timeProvider)
    : ICommandHandler<RefreshTokenCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(
        RefreshTokenCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var tokenHash = tokenService.HashRefreshToken(command.RefreshToken.Trim());
        var utcNow = timeProvider.GetUtcNow();

        var storedToken = await context.RefreshTokens
            .Include(rt => rt.AppUser)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        if (storedToken.IsRevoked)
        {
            await RevokeTokenFamilyAsync(
                storedToken.FamilyId,
                utcNow,
                command.IpAddress,
                "Token reuse detected",
                cancellationToken);

            throw new UnauthorizedAccessException("Refresh token has been revoked. Please sign in again.");
        }

        if (storedToken.IsExpired(utcNow))
        {
            storedToken.RevokedAt = utcNow;
            storedToken.RevokedByIp = TruncateIp(command.IpAddress);
            storedToken.RevokedReason = "Expired";
            await context.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedAccessException("Refresh token has expired. Please sign in again.");
        }

        if (!storedToken.AppUser.IsActive)
        {
            await RevokeTokenFamilyAsync(
                storedToken.FamilyId,
                utcNow,
                command.IpAddress,
                "User inactive",
                cancellationToken);

            throw new ForbiddenAccessException("Account is inactive. Contact your administrator.");
        }

        // Issue replacement tokens inside the same family before marking the presented token as rotated.
        var response = await sessionService.IssueSessionAsync(
            storedToken.AppUser,
            storedToken.AuthProvider,
            storedToken.FamilyId,
            command.IpAddress,
            command.UserAgent,
            cancellationToken);

        storedToken.RevokedAt = utcNow;
        storedToken.RevokedByIp = TruncateIp(command.IpAddress);
        storedToken.RevokedReason = "Rotated";
        storedToken.ReplacedByTokenHash = tokenService.HashRefreshToken(response.RefreshToken);

        await context.SaveChangesAsync(cancellationToken);

        return response;
    }

    private async Task RevokeTokenFamilyAsync(
        Guid familyId,
        DateTimeOffset utcNow,
        string? ipAddress,
        string reason,
        CancellationToken cancellationToken)
    {
        var activeTokens = await context.RefreshTokens
            .Where(rt => rt.FamilyId == familyId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = utcNow;
            token.RevokedByIp = TruncateIp(ipAddress);
            token.RevokedReason = reason;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static string? TruncateIp(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return null;
        }

        var trimmed = ipAddress.Trim();
        return trimmed.Length <= 64 ? trimmed : trimmed[..64];
    }
}
