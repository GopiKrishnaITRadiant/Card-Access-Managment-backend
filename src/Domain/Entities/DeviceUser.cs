using CardAccessManagement.Domain.Common;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Domain.Entities;

public class DeviceUser : BaseAuditableEntity
{
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    // The "Device Code": system assigned, never edited after creation
    public string DeviceUserId { get; set; } = string.Empty;

    public short Privilege { get; set; }
    public DeviceUserSyncStatus SyncStatus { get; set; } = DeviceUserSyncStatus.Pending;
    public DateTimeOffset? LastSyncedAt { get; set; }
}
