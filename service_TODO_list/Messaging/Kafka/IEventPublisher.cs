using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Kafka;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent;
}