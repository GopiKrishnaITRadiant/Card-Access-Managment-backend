namespace CardAccessManagement.Application.Auth.Common;

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    string TokenType,
    AuthUserDto User);

public sealed record AuthUserDto(
    int Id,
    string Email,
    string DisplayName,
    string Role,
    int? EmployeeId,
    int? TeamId,
    bool IsLocalUser,
    bool IsEntraUser,
    bool IsEmailVerified,
    DateTimeOffset? LastLoginAt);
