using service_TODO_list.Messaging.Events.Attributes;

namespace service_TODO_list.Messaging.Events;

[IntegrationEventType("note_created")]
public sealed record NoteCreatedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    long? CategoryId,
    string Title,
    bool IsPinned,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteCreatedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("note_updated")]
public sealed record NoteUpdatedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    long? CategoryId,
    string Title,
    bool IsPinned,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteUpdatedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("note_patched")]
public sealed record NotePatchedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    long? CategoryId,
    string? Title,
    bool? IsPinned,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NotePatchedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);

[IntegrationEventType("note_deleted")]
public sealed record NoteDeletedEvent(
    Guid EventId,
    long NoteId,
    long UserId,
    string CorrelationId,
    DateTime OccurredAtUtc)
    : IntegrationEvent(typeof(NoteDeletedEvent), EventId, "note", NoteId, UserId, CorrelationId, OccurredAtUtc);