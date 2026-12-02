namespace CardAccessManagement.Domain.Entities;

public class DeviceJob : BaseAuditableEntity
{
    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public DeviceJobType JobType { get; set; }

    // jsonb column: configure with HasColumnType("jsonb")
    public string? Payload { get; set; }

    public DeviceJobStatus Status { get; set; } = DeviceJobStatus.Pending;
    public int Attempts { get; set; }
    public string? ErrorMessage { get; set; }

    public int? RequestedBy { get; set; }
    public AppUser? RequestedByUser { get; set; }

    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
