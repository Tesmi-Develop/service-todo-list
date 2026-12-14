namespace service_TODO_list.Messaging.Kafka;

public interface IEventProcessor
{
    Task ProcessAsync(IntegrationEvent @event, CancellationToken cancellationToken);
}