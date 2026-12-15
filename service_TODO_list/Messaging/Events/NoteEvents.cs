using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

[IntegrationEventType("note_created")]
public sealed record NoteCreatedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    string Title,
    string Status,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteCreatedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("note_updated")]
public sealed record NoteUpdatedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    string Title,
    string Status,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteUpdatedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("note_status_changed")]
public sealed record NoteStatusChangedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    string OldStatus,
    string NewStatus,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteStatusChangedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("note_deleted")]
public sealed record NoteDeletedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteDeletedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);