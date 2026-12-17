namespace service_TODO_list.Exceptions;

public class ConflictException: AppException
{
    public ConflictException(string message)
        : base(message,
            StatusCodes.Status409Conflict,
            "Conflict")
    {
    }
}