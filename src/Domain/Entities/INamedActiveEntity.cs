namespace CardAccessManagement.Domain.Entities;

public interface INamedActiveEntity
{
    string Name { get; set; }
    bool IsActive { get; set; }
}