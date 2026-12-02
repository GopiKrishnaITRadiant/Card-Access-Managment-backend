namespace CardAccessManagement.Domain.Common;

public interface IDomainEvent { }

public abstract record BaseEvent : IDomainEvent;