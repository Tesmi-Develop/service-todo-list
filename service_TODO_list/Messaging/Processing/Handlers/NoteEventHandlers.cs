using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Processing.Handlers;

[HandlesEventType("note_created")]
public sealed class NoteCreatedEventHandler(
    ILogger<NoteCreatedEventHandler> logger) : IIntegrationEventHandler<NoteCreatedEvent>
{
    public Task HandleAsync(NoteCreatedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for note #{NoteId} [user {UserId}, title='{Title}', status={Status}]",
            @event.EventType,
            @event.EventId,
            @event.NoteId,
            @event.UserId,
            @event.Title,
            @event.Status);

        return Task.CompletedTask;
    }
}

[HandlesEventType("note_updated")]
public sealed class NoteUpdatedEventHandler(
    ILogger<NoteUpdatedEventHandler> logger) : IIntegrationEventHandler<NoteUpdatedEvent>
{
    public Task HandleAsync(NoteUpdatedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for note #{NoteId} [user {UserId}, title='{Title}', status={Status}]",
            @event.EventType,
            @event.EventId,
            @event.NoteId,
            @event.UserId,
            @event.Title,
            @event.Status);

        return Task.CompletedTask;
    }
}

[HandlesEventType("note_status_changed")]
public sealed class NoteStatusChangedEventHandler(
    ILogger<NoteStatusChangedEventHandler> logger) : IIntegrationEventHandler<NoteStatusChangedEvent>
{
    public Task HandleAsync(NoteStatusChangedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for note #{NoteId} [user {UserId}, {OldStatus} -> {NewStatus}]",
            @event.EventType,
            @event.EventId,
            @event.NoteId,
            @event.UserId,
            @event.OldStatus,
            @event.NewStatus);

        return Task.CompletedTask;
    }
}

[HandlesEventType("note_deleted")]
public sealed class NoteDeletedEventHandler(
    ILogger<NoteDeletedEventHandler> logger) : IIntegrationEventHandler<NoteDeletedEvent>
{
    public Task HandleAsync(NoteDeletedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for note #{NoteId} [user {UserId}]",
            @event.EventType,
            @event.EventId,
            @event.NoteId,
            @event.UserId);

        return Task.CompletedTask;
    }
}