namespace service_TODO_list.Contracts;

public sealed record ApiErrorResponse(
    int Status,
    string Error,
    string Message,
    IReadOnlyDictionary<string, string>? Fields = null);