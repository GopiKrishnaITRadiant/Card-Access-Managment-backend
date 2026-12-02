namespace CardAccessManagement.Domain.Entities;

public class AuditLog : BaseEntity
{
    public int? AppUserId { get; set; }
    public AppUser? AppUser { get; set; }

    public string EntityName { get; set; } = string.Empty;   // e.g. "User"
    public string EntityId { get; set; } = string.Empty;
    public AuditLogType Type { get; set; }
    public string? OldValuesJson { get; set; }       // JSON: { "ActQty": 500 }
    public string? NewValuesJson { get; set; }        // JSON: { "ActQty": 600 }
    public string? ChangedColumnsJson { get; set; }   // JSON array: ["ActQty"]
    public string? IpAddress { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
