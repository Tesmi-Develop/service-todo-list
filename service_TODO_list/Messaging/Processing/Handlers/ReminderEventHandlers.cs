using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Processing.Handlers;

[HandlesEventType("reminder_scheduled")]
public sealed class ReminderScheduledEventHandler(
    ILogger<ReminderScheduledEventHandler> logger) : IIntegrationEventHandler<ReminderScheduledEvent>
{
    public Task HandleAsync(ReminderScheduledEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [note {NoteId}, user {UserId}, remindAt={RemindAtUtc:O}, status={Status}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
            @event.NoteId,
            @event.UserId,
            @event.RemindAtUtc,
            @event.Status);

        return Task.CompletedTask;
    }
}

[HandlesEventType("reminder_status_changed")]
public sealed class ReminderStatusChangedEventHandler(
    ILogger<ReminderStatusChangedEventHandler> logger) : IIntegrationEventHandler<ReminderStatusChangedEvent>
{
    public Task HandleAsync(ReminderStatusChangedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [note {NoteId}, user {UserId}, {OldStatus} -> {NewStatus}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
            @event.NoteId,
            @event.UserId,
            @event.OldStatus,
            @event.NewStatus);

        return Task.CompletedTask;
    }
}

[HandlesEventType("reminder_deleted")]
public sealed class ReminderDeletedEventHandler(
    ILogger<ReminderDeletedEventHandler> logger) : IIntegrationEventHandler<ReminderDeletedEvent>
{
    public Task HandleAsync(ReminderDeletedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [note {NoteId}, user {UserId}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
            @event.NoteId,
            @event.UserId);

        return Task.CompletedTask;
    }
}