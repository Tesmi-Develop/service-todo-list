namespace service_TODO_list.Contracts;

public sealed record BadFormatResponse(
    int Status,
    string Error,
    string Message,
    IReadOnlyDictionary<string, string[]> Fields) 
    : ApiErrorResponse(Status, Error, Message);