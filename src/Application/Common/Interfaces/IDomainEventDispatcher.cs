using CardAccessManagement.Domain.Common;

namespace CardAccessManagement.Application.Common.Interfaces;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<BaseEvent> domainEvents, CancellationToken cancellationToken = default);
}