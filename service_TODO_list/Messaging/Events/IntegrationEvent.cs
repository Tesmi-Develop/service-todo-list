using System.Reflection;
using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

public abstract record IntegrationEvent(
    Guid EventId,
    string EntityType,
    long EntityId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
{
    public string EventType => ResolveEventType(GetType());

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
        _ = derivedType;
    }

    private static string ResolveEventType(Type type)
    {
        var attr = type.GetCustomAttribute<IntegrationEventTypeAttribute>(inherit: false);
        if (attr is null || string.IsNullOrWhiteSpace(attr.EventType))
            return string.Empty;

        return attr.EventType;
    }
}