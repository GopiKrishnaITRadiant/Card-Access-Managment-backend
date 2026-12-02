
using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Application.Common.Interfaces;

public interface IDomainEventHandler<in TEvent> where TEvent : BaseEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken = default);
}