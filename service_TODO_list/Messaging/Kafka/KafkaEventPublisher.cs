using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Kafka;

public sealed class KafkaEventPublisher(
    IProducer<string, string> producer,
    IOptions<KafkaSettings> settings,
    ILogger<KafkaEventPublisher> logger) : IEventPublisher
{
    private readonly KafkaSettings _settings = settings.Value;
    
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent
    {
        var payload = JsonSerializer.Serialize(@event);

        var headers = new Headers
        {
            { "X-Event-Type", Encoding.UTF8.GetBytes(@event.EventType) }
        };

        if (!string.IsNullOrWhiteSpace(@event.CorrelationId))
            headers.Add("X-Correlation-Id", Encoding.UTF8.GetBytes(@event.CorrelationId));

        var kafkaMessage = new Message<string, string>
        {
            Key = $"{@event.EntityType}:{@event.EntityId}",
            Value = payload,
            Headers = headers
        };

        var deliveryResult = await producer.ProduceAsync(_settings.Topic, kafkaMessage, cancellationToken);

        logger.LogInformation(
            "Published {EventType} ({EventId}) to {Topic} [partition {Partition}, offset {Offset}]",
            @event.EventType,
            @event.EventId,
            deliveryResult.Topic,
            deliveryResult.Partition.Value,
            deliveryResult.Offset.Value);
    }
}