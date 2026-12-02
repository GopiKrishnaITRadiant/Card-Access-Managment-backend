using CardAccessManagement.Domain.Common;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Domain.Entities;

public class EmployeeCard : BaseAuditableEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public string CardNumber { get; set; } = string.Empty;
    public CardStatus Status { get; set; } = CardStatus.Pending;

    public int? AssignedBy { get; set; }
    public AppUser? AssignedByUser { get; set; }

    public DateTimeOffset AssignedAt { get; set; }
    public DateTimeOffset? DeactivatedAt { get; set; }
}
