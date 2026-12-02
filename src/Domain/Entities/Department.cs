namespace CardAccessManagement.Domain.Entities;

public class Department : BaseAuditableEntity, INamedActiveEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
