using System.Text.Json.Serialization;

namespace service_TODO_list.Contracts.Responses;

public record ApiErrorResponse(
    int Status,
    string Error,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    IReadOnlyDictionary<string, string[]>? Fields = null)
{
    public ApiErrorResponse(int status, string error, string message, IReadOnlyDictionary<string, string> fields)
        : this(
            status, 
            error,
            message, 
            fields.ToDictionary(kvp => kvp.Key, kvp => new[] {kvp.Value})
        )
    {
    }
    
    public static ApiErrorResponse BadFormat(IReadOnlyDictionary<string, string[]>? fields = null)
    {
        return new ApiErrorResponse(
            StatusCodes.Status400BadRequest, 
            "Bad Request",
            "Check request fields", 
            fields
        );
    }
    
    public static ApiErrorResponse BadFormat(IReadOnlyDictionary<string, string> fields) =>
        BadFormat(fields.ToDictionary(kvp => kvp.Key, kvp => new[] {kvp.Value}));
    
    public static ApiErrorResponse ServiceUnavailable(IReadOnlyDictionary<string, string[]>? fields = null)
    {
        return new ApiErrorResponse(
            StatusCodes.Status503ServiceUnavailable, 
            "Service Unavailable",
            "One or more services are unavailable", 
            fields
        );
    }
    
    public static ApiErrorResponse ServiceUnavailable(IReadOnlyDictionary<string, string> fields) =>
        ServiceUnavailable(fields.ToDictionary(kvp => kvp.Key, kvp => new[] {kvp.Value}));
}