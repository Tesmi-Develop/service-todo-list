using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

[IntegrationEventType("reminder_scheduled")]
public sealed record ReminderScheduledEvent(
    Guid EventId,
    long ReminderId,
    long UserId,
    string Title,
    DateTime RemindAtUtc,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderScheduledEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("reminder_updated")]
public sealed record ReminderUpdatedEvent(
    Guid EventId,
    long ReminderId,
    long UserId,
    string Title,
    DateTime RemindAtUtc,
    string Status,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderUpdatedEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("reminder_status_changed")]
public sealed record ReminderStatusChangedEvent(
    Guid EventId,
    long ReminderId,
    long UserId,
    string OldStatus,
    string NewStatus,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderStatusChangedEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("reminder_deleted")]
public sealed record ReminderDeletedEvent(
    Guid EventId,
    long ReminderId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderDeletedEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);