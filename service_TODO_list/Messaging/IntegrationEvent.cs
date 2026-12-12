using System.Reflection;
using service_TODO_list.Messaging.Attributes;

namespace service_TODO_list.Messaging;

public abstract record IntegrationEvent(
    Guid EventId,
    string EntityType,
    long EntityId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
{
    public string EventType { get; } = ResolveEventType(typeof(IntegrationEvent));

    private protected IntegrationEvent(
        Type derivedType,
        Guid eventId,
        string entityType,
        long entityId,
        long userId,
        string correlationId,
        DateTime occurredAtUtc)
        : this(eventId, entityType, entityId, userId, correlationId, occurredAtUtc)
    {
        EventType = ResolveEventType(derivedType);
    }

    private static string ResolveEventType(Type type)
    {
        var attr = type.GetCustomAttribute<IntegrationEventTypeAttribute>(inherit: false);
        if (attr is null || string.IsNullOrWhiteSpace(attr.EventType))
            throw new InvalidOperationException($"Type '{type.Name}' must define a non-empty [IntegrationEventType].");

        return attr.EventType;
    }
}