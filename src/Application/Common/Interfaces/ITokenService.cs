using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Common.Interfaces;

public sealed record AccessTokenResult(string Token, DateTimeOffset ExpiresAt);

public sealed record RefreshTokenResult(string RawToken, string TokenHash, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessTokenResult GenerateAccessToken(AppUser user, AuthProvider authProvider);

    RefreshTokenResult GenerateRefreshToken();

    string HashRefreshToken(string rawToken);
}
