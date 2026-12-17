namespace service_TODO_list.Messaging.Processing;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class HandlesEventTypeAttribute(string eventType) : Attribute
{
    public string EventType { get; } = eventType;
}