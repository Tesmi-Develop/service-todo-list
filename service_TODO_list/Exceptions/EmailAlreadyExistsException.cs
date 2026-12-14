namespace service_TODO_list.Exceptions;

public class EmailAlreadyExistsException(
    string message,
    int statusCode,
    string error,
    IReadOnlyDictionary<string, string>? fields = null)
    : AppException(message, statusCode, error, fields);Z