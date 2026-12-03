using CardAccessManagement.Application.Common.Interfaces;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Auth.Logout;

public sealed class LogoutCommandHandler(
    IApplicationDbContext context,
    IValidator<LogoutCommand> validator,
    ITokenService tokenService,
    TimeProvider timeProvider)
    : ICommandHandler<LogoutCommand>
{
    public async Task Handle(
        LogoutCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var tokenHash = tokenService.HashRefreshToken(command.RefreshToken.Trim());
        var storedToken = await context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow();
        var ipAddress = TruncateIp(command.IpAddress);

        if (command.RevokeAllSessions)
        {
            var activeTokens = await context.RefreshTokens
                .Where(rt => rt.AppUserId == storedToken.AppUserId && rt.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = utcNow;
                token.RevokedByIp = ipAddress;
                token.RevokedReason = "User logout (all sessions)";
            }
        }
        else if (!storedToken.IsRevoked)
        {
            storedToken.RevokedAt = utcNow;
            storedToken.RevokedByIp = ipAddress;
            storedToken.RevokedReason = "User logout";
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
