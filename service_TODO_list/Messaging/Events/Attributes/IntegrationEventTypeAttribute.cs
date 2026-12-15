namespace service_TODO_list.Messaging.Events.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class IntegrationEventTypeAttribute(string eventType) : Attribute
{
    public string EventType { get; } = eventType;
}