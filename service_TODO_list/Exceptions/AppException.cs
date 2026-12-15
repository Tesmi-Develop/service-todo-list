namespace service_TODO_list.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Error { get; }

    protected AppException(
        string message,
        int statusCode,
        string error)
        : base(message)
    {
        StatusCode = statusCode;
        Error = error;
    }
}