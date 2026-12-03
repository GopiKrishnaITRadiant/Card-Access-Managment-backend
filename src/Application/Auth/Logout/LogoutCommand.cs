namespace CardAccessManagement.Application.Auth.Logout;

public sealed record LogoutCommand(
    string RefreshToken,
    bool RevokeAllSessions = false,
    string? IpAddress = null);
