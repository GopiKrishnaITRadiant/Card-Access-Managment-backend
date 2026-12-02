using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace CardAccessManagement.Infrastructure.Data.Interceptors;

public class DomainEventDispatcher(IServiceProvider serviceProvider) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IEnumerable<BaseEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            var handlers = serviceProvider.GetServices(handlerType);

            foreach (var handler in handlers)
            {
                var method = handlerType.GetMethod(nameof(IDomainEventHandler<BaseEvent>.Handle));
                await (Task)method!.Invoke(handler, [domainEvent, cancellationToken])!;
            }
        }
    }
}