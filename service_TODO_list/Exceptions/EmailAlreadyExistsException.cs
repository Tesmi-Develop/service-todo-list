namespace service_TODO_list.Exceptions;

public class EmailAlreadyExistsException(
    string message,
    int statusCode,
    string error)
    : AppException(message, statusCode, error);