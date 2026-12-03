namespace CardAccessManagement.Application.Auth.MicrosoftLogin;

public sealed record MicrosoftLoginCommand(
    string IdToken,
    string? IpAddress = null,
    string? UserAgent = null);
