using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Processing.Handlers;

[HandlesEventType("reminder_scheduled")]
public sealed class ReminderScheduledEventHandler(
    ILogger<ReminderScheduledEventHandler> logger) : IIntegrationEventHandler<ReminderScheduledEvent>
{
    public Task HandleAsync(ReminderScheduledEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [user {UserId}, title='{Title}', remindAt={RemindAtUtc:O}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
            @event.UserId,
            @event.Title,
            @event.RemindAtUtc);

        return Task.CompletedTask;
    }
}

[HandlesEventType("reminder_updated")]
public sealed class ReminderUpdatedEventHandler(
    ILogger<ReminderUpdatedEventHandler> logger) : IIntegrationEventHandler<ReminderUpdatedEvent>
{
    public Task HandleAsync(ReminderUpdatedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [user {UserId}, title='{Title}', remindAt={RemindAtUtc:O}, status={Status}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
            @event.UserId,
            @event.Title,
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
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [user {UserId}, {OldStatus} -> {NewStatus}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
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
            "Handling {EventType} ({EventId}) for reminder #{ReminderId} [user {UserId}]",
            @event.EventType,
            @event.EventId,
            @event.ReminderId,
            @event.UserId);

        return Task.CompletedTask;
    }
}