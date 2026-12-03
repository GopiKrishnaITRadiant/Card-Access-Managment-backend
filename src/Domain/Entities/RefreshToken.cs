using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Domain.Entities;

public class RefreshToken : BaseAuditableEntity
{
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;

    public Guid FamilyId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public AuthProvider AuthProvider { get; set; } = AuthProvider.Local;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public string? RevokedReason { get; set; }
    public string? CreatedByIp { get; set; }
    public string? RevokedByIp { get; set; }
    public string? UserAgent { get; set; }

    public bool IsRevoked => RevokedAt.HasValue;

    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAt;

    public bool IsActive(DateTimeOffset utcNow) => !IsRevoked && !IsExpired(utcNow);
}
