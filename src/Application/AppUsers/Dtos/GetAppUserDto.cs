namespace CardAccessManagement.Application.AppUsers.Dtos;

public sealed record GetAppUserDto
{
    public string Email { get; init; } = string.Empty;
    public string? DisplayName { get; init; }
    public string? Employee { get; init; }
    public string? Team { get; init; }
    public bool IsActive { get; init; }
    public DateTimeOffset? LastLoginedAt {get;init;}
}