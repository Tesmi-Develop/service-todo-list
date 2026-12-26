using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

[IntegrationEventType("category_created")]
public sealed record CategoryCreatedEvent(
    Guid EventId,
    long CategoryId,
    long UserId,
    string Name,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(CategoryCreatedEvent), EventId, "category", CategoryId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("category_updated")]
public sealed record CategoryUpdatedEvent(
    Guid EventId,
    long CategoryId,
    long UserId,
    string Name,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(CategoryUpdatedEvent), EventId, "category", CategoryId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("category_deleted")]
public sealed record CategoryDeletedEvent(
    Guid EventId,
    long CategoryId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(CategoryDeletedEvent), EventId, "category", CategoryId, UserId, CorrelationId, OccurredAtUtc);