namespace CardAccessManagement.Application.Auth.Refresh;

public sealed record RefreshTokenCommand(
    string RefreshToken,
    string? IpAddress = null,
    string? UserAgent = null);
