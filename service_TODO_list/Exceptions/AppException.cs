namespace service_TODO_list.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Error { get; }
    public IReadOnlyDictionary<string, string>? Fields { get; }

    protected AppException(
        string message,
        int statusCode,
        string error,
        IReadOnlyDictionary<string, string>? fields = null)
        : base(message)
    {
        StatusCode = statusCode;
        Error = error;
        Fields = fields;
    }
}