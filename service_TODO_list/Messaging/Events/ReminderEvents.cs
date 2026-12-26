using System.Text.Json.Serialization;
using service_TODO_list.Entities;
using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

[IntegrationEventType("reminder_scheduled")]
public sealed record ReminderScheduledEvent(
    Guid EventId,
    long ReminderId,
    long NoteId,
    long UserId,
    DateTime RemindAtUtc,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    ReminderStatus Status,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderScheduledEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("reminder_status_changed")]
public sealed record ReminderStatusChangedEvent(
    Guid EventId,
    long ReminderId,
    long NoteId,
    long UserId,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    ReminderStatus OldStatus,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    ReminderStatus NewStatus,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderStatusChangedEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("reminder_deleted")]
public sealed record ReminderDeletedEvent(
    Guid EventId,
    long ReminderId,
    long NoteId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(ReminderDeletedEvent), EventId, "reminder", ReminderId, UserId, CorrelationId, OccurredAtUtc);