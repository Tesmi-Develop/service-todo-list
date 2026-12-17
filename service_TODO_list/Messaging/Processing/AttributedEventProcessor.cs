using System.Collections.Frozen;
using System.Linq.Expressions;
using System.Reflection;
using service_TODO_list.Messaging.Events;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Messaging.Processing.Handlers;

namespace service_TODO_list.Messaging.Processing;

public sealed class AttributedEventProcessor(
    IServiceScopeFactory scopeFactory,
    ILogger<AttributedEventProcessor> logger) : IEventProcessor
{
    private delegate Task HandlerInvoker(
        IServiceProvider services,
        IntegrationEvent @event,
        CancellationToken cancellationToken);

    private static readonly FrozenDictionary<string, HandlerInvoker> HandlersByEventType = DiscoverHandlers();

    public async Task ProcessAsync(IntegrationEvent @event, CancellationToken cancellationToken)
    {
        if (!HandlersByEventType.TryGetValue(@event.EventType, out var invoker))
        {
            logger.LogWarning("No event handler registered for eventType '{EventType}', skipping event {EventId}", @event.EventType, @event.EventId);
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        await invoker(scope.ServiceProvider, @event, cancellationToken);
    }

    private static FrozenDictionary<string, HandlerInvoker> DiscoverHandlers()
    {
        var map = new Dictionary<string, HandlerInvoker>(StringComparer.Ordinal);
        var assembly = typeof(AttributedEventProcessor).Assembly;

        foreach (var handlerType in assembly.GetTypes())
        {
            if (handlerType.IsAbstract || handlerType.IsInterface)
                continue;

            var attr = handlerType.GetCustomAttribute<HandlesEventTypeAttribute>(inherit: false);
            if (attr is null || string.IsNullOrWhiteSpace(attr.EventType))
                continue;

            var handlerInterface = handlerType.GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>));

            if (handlerInterface is null)
                continue;

            var eventType = handlerInterface.GetGenericArguments()[0];
            if (!typeof(IntegrationEvent).IsAssignableFrom(eventType))
                continue;

            var invoker = BuildInvoker(handlerInterface, eventType);

            if (!map.TryAdd(attr.EventType, invoker))
                throw new InvalidOperationException($"Duplicate event handler for eventType '{attr.EventType}'.");
        }

        return map.ToFrozenDictionary();
    }

    private static HandlerInvoker BuildInvoker(Type handlerInterface, Type eventType)
    {
        var servicesParam = Expression.Parameter(typeof(IServiceProvider), "services");
        var eventParam = Expression.Parameter(typeof(IntegrationEvent), "event");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "cancellationToken");

        var getRequiredServiceMethod = typeof(ServiceProviderServiceExtensions)
            .GetMethod(nameof(ServiceProviderServiceExtensions.GetRequiredService), [typeof(IServiceProvider)])!;

        var resolveCall = Expression.Call(
            getRequiredServiceMethod.MakeGenericMethod(handlerInterface),
            servicesParam);

        var handleMethod = handlerInterface.GetMethod(nameof(IIntegrationEventHandler<IntegrationEvent>.HandleAsync))!;
        var typedEvent = Expression.Convert(eventParam, eventType);
        var invokeCall = Expression.Call(resolveCall, handleMethod, typedEvent, ctParam);

        return Expression.Lambda<HandlerInvoker>(invokeCall, servicesParam, eventParam, ctParam).Compile();
    }
}