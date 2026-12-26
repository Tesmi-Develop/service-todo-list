using service_TODO_list.Messaging.Events;

namespace service_TODO_list.Messaging.Processing.Handlers;

[HandlesEventType("category_created")]
public sealed class CategoryCreatedEventHandler(
    ILogger<CategoryCreatedEventHandler> logger) : IIntegrationEventHandler<CategoryCreatedEvent>
{
    public Task HandleAsync(CategoryCreatedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for category #{CategoryId} [user {UserId}, name='{Name}']",
            @event.EventType,
            @event.EventId,
            @event.CategoryId,
            @event.UserId,
            @event.Name);

        return Task.CompletedTask;
    }
}

[HandlesEventType("category_updated")]
public sealed class CategoryUpdatedEventHandler(
    ILogger<CategoryUpdatedEventHandler> logger) : IIntegrationEventHandler<CategoryUpdatedEvent>
{
    public Task HandleAsync(CategoryUpdatedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for category #{CategoryId} [user {UserId}, name='{Name}']",
            @event.EventType,
            @event.EventId,
            @event.CategoryId,
            @event.UserId,
            @event.Name);

        return Task.CompletedTask;
    }
}

[HandlesEventType("category_deleted")]
public sealed class CategoryDeletedEventHandler(
    ILogger<CategoryDeletedEventHandler> logger) : IIntegrationEventHandler<CategoryDeletedEvent>
{
    public Task HandleAsync(CategoryDeletedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling {EventType} ({EventId}) for category #{CategoryId} [user {UserId}]",
            @event.EventType,
            @event.EventId,
            @event.CategoryId,
            @event.UserId);

        return Task.CompletedTask;
    }
}