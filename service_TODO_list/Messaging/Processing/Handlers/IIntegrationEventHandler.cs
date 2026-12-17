using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Processing.Handlers;

public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IntegrationEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}