using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Domain.Entities;

public class Holiday : BaseAuditableEntity
{
    public int HolidayGroupId { get; set; }
    public HolidayGroup HolidayGroup { get; set; } = null!;

    public DateOnly HolidayDate { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
