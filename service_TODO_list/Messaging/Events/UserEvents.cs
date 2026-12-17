using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

[IntegrationEventType("user_registered")]
public sealed record UserRegisteredEvent(
    Guid EventId,
    long UserId,
    string Email,
    string DisplayName,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(UserRegisteredEvent), EventId, "user", UserId, UserId, CorrelationId, OccurredAtUtc);