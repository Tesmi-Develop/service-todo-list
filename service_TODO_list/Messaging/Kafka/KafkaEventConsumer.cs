using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using service_TODO_list.Messaging.Events;
using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Kafka;

public sealed class KafkaEventConsumer(
    IOptions<KafkaSettings> settings,
    IProducer<string, string> dlqProducer,
    IEventProcessor eventProcessor,
    ILogger<KafkaEventConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly Dictionary<string, Type> EventTypesByName = DiscoverEventTypes();

    private readonly KafkaSettings _settings = settings.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            GroupId = _settings.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe(_settings.Topic);

        logger.LogInformation(
            "Kafka consumer subscribed to {Topic} with group {GroupId}",
            _settings.Topic,
            _settings.GroupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = consumer.Consume(stoppingToken);
                if (consumeResult?.Message is null)
                    continue;

                await HandleMessageAsync(consumeResult.Message, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (ConsumeException ex)
            {
                logger.LogError(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error in Kafka consumer loop");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }

        consumer.Close();
    }

    private static Dictionary<string, Type> DiscoverEventTypes()
    {
        var map = new Dictionary<string, Type>(StringComparer.Ordinal);
        var assembly = typeof(IntegrationEvent).Assembly;

        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || !typeof(IntegrationEvent).IsAssignableFrom(type))
                continue;

            var attr = type.GetCustomAttribute<IntegrationEventTypeAttribute>(inherit: false);
            if (attr is null || string.IsNullOrWhiteSpace(attr.EventType))
                continue;

            map[attr.EventType] = type;
        }

        return map;
    }

    private async Task HandleMessageAsync(Message<string, string> message, CancellationToken cancellationToken)
    {
        var (evt, rejectReason) = ParseMessage(message.Value);

        if (rejectReason is not null || evt is null)
        {
            logger.LogWarning("Rejected Kafka message ({Reason}). Key={Key}", rejectReason ?? "Unknown error", message.Key);
            await SendToDlqAsync(message, rejectReason ?? "Unknown error", cancellationToken);
            return;
        }

        try
        {
            await eventProcessor.ProcessAsync(evt, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process event {EventId} ({EventType})", evt.EventId, evt.EventType);
            await SendToDlqAsync(message, $"Processing error: {ex.Message}", cancellationToken);
        }
    }

    private static (IntegrationEvent? Event, string? RejectReason) ParseMessage(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return (null, "Empty message payload");

        string? eventType;
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return (null, "JSON root must be an object");

            TryGetStringProperty(root, "eventType", out eventType);
        }
        catch (JsonException ex)
        {
            return (null, $"Invalid JSON: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(eventType))
            return (null, "Missing eventType");

        if (!EventTypesByName.TryGetValue(eventType, out var targetType))
            return (null, $"Unsupported eventType '{eventType}'");

        try
        {
            if (JsonSerializer.Deserialize(payload, targetType, SerializerOptions) is not IntegrationEvent parsed)
                return (null, $"Failed to deserialize '{eventType}': payload is null");

            if (parsed.EventId == Guid.Empty || parsed.EntityId <= 0 || parsed.UserId <= 0)
                return (null, "Missing or invalid required base fields (EventId, EntityId, UserId)");

            return (parsed, null);
        }
        catch (JsonException ex)
        {
            return (null, $"Failed to deserialize '{eventType}': {ex.Message}");
        }
    }

    private static bool TryGetStringProperty(JsonElement root, string propertyName, [MaybeNullWhen(false)]out string value)
    {
        value = null;
        
        foreach (var prop in root.EnumerateObject())
        {
            if (!string.Equals(prop.Name, propertyName, StringComparison.OrdinalIgnoreCase) ||
                prop.Value.ValueKind != JsonValueKind.String) 
                continue;
            
            value = prop.Value.GetString()!;
            return true;
        }

        return false;
    }

    private async Task SendToDlqAsync(
        Message<string, string> original,
        string reason,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.DlqTopic))
            return;

        try
        {
            var headers = new Headers();
            if (original.Headers is not null)
                foreach (var header in original.Headers)
                    headers.Add(header.Key, header.GetValueBytes());
            
            headers.Add("X-Error-Reason", Encoding.UTF8.GetBytes(reason));

            await dlqProducer.ProduceAsync(
                _settings.DlqTopic,
                new Message<string, string>
                {
                    Key = original.Key,
                    Value = original.Value,
                    Headers = headers
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to publish rejected message to DLQ topic {DlqTopic}", _settings.DlqTopic);
        }
    }
}