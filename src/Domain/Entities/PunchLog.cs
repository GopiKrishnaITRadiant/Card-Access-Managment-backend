using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Domain.Entities;

// Table is partitioned by month on PunchTime, so the primary key is
// composite: configure HasKey(x => new { x.Id, x.PunchTime }).
public class PunchLog : BaseEntity
{
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public string DeviceUserId { get; set; } = string.Empty;

    // Null means an unmatched punch, kept for review
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTimeOffset PunchTime { get; set; }
    public short? VerifyMode { get; set; }
    public short? InOutState { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
