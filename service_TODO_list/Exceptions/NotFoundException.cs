using System.Net;

namespace service_TODO_list.Exceptions;

public class NotFoundException(string message)
    : AppException(message, (int)HttpStatusCode.NotFound, "Not Found");