using System.Reflection;
using service_TODO_list.Messaging.Processing;
using service_TODO_list.Messaging.Processing.Handlers;

namespace service_TODO_list.Extensions;

public static class EventHandlerRegistrationExtensions
{
    public static IServiceCollection AddEventHandlers(this IServiceCollection services, Assembly assembly)
    {
        foreach (var handlerType in assembly.GetTypes())
        {
            if (handlerType.IsAbstract || handlerType.IsInterface)
                continue;

            if (handlerType.GetCustomAttribute<HandlesEventTypeAttribute>(inherit: false) is null)
                continue;

            var handlerInterface = handlerType.GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>));

            if (handlerInterface is not null)
                services.AddScoped(handlerInterface, handlerType);
        }

        return services;
    }
}