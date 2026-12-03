namespace CardAccessManagement.Domain.Entities;

public class AppUser : BaseAuditableEntity
{
    public Guid? EntraObjectId { get; set; }

    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    public string? PasswordHash { get; set; }

    public bool IsEmailVerified { get; set; } = false;

    public bool IsLocalUser { get; set; } = true;
    public bool IsEntraUser { get; set; } = false;

    public AppUserRole Role { get; set; } = AppUserRole.ITAdmin;

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    // Team Scoping
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}