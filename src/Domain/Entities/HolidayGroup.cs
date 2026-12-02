using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Domain.Entities;

public class HolidayGroup : BaseAuditableEntity, INamedActiveEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Holiday> Holidays { get; set; } = new List<Holiday>();
}
