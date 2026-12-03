namespace CardAccessManagement.Application.Auth.Login;

public sealed record AppUserLoginCommand(
    string Email,
    string Password,
    string? IpAddress = null,
    string? UserAgent = null);
