namespace service_TODO_list.Messaging.Processing;

[HandlesEventType("user_registered")]
public sealed class UserRegisteredEventHandler(
    ILogger<UserRegisteredEventHandler> logger) : IIntegrationEventHandler<UserRegisteredEvent>
{
    public Task HandleAsync(UserRegisteredEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for user #{UserId} [email={Email}, name={DisplayName}]",
            @event.EventType,
            @event.EventId,
            @event.UserId,
            @event.Email,
            @event.DisplayName);

        return Task.CompletedTask;
    }
}