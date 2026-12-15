namespace service_TODO_list.Exceptions;

public class BadFormatException: AppException
{
    public IReadOnlyDictionary<string, string[]> Fields { get; }
    
    public BadFormatException(IReadOnlyDictionary<string, string[]> fields)
        : base("Check request fields",
            StatusCodes.Status400BadRequest,
            "Bad Request")
    {
        Fields = fields;
    }
    
    public BadFormatException(IReadOnlyDictionary<string, string> fields)
        : this(
            fields.ToDictionary(
                entry => entry.Key, entry => new[] { entry.Value }
                )
            )
    {
    }
}