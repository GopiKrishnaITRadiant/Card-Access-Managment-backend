using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Domain.Entities;

public class ShiftGroup : BaseAuditableEntity, INamedActiveEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
