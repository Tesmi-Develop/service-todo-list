namespace service_TODO_list.Contracts;

public record ApiErrorResponse(
    int Status,
    string Error,
    string Message);