namespace service_TODO_list.Utilities.Correlation;

public interface ICorrelationIdProvider
{
    string CorrelationId { get; }
}