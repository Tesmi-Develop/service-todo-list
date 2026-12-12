using service_TODO_list.Messaging.Attributes;

namespace service_TODO_list.Messaging;

[IntegrationEventType("user_registered")]
public sealed record UserRegisteredEvent(
    Guid EventId,
    long UserId,
    string Email,
    string DisplayName,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(UserRegisteredEvent), EventId, "user", UserId, UserId, CorrelationId, OccurredAtUtc);