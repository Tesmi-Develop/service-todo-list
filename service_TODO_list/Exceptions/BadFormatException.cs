namespace service_TODO_list.Exceptions;

public class BadFormatException(IReadOnlyDictionary<string, string[]> fields)
    : AppException(
        "Check request fields",
        StatusCodes.Status400BadRequest,
        "Bad Request")
{
    public BadFormatException(IReadOnlyDictionary<string, string> fields)
        : this(
            fields.ToDictionary(
                entry => entry.Key, entry => new[] { entry.Value }
                )
            )
    {
    }

    public IReadOnlyDictionary<string, string[]> Fields { get; } = fields;
}