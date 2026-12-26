namespace service_TODO_list.Utilities.Correlation;

public sealed class CorrelationIdContext : ICorrelationIdProvider
{
    public string CorrelationId { get; internal set; } = string.Empty;
}