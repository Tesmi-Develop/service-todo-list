namespace service_TODO_list.Contracts;

public sealed record ServiceUnavailableResponse(
    IReadOnlyDictionary<string, string>? Fields = null)
    : ApiErrorResponse(
        StatusCodes.Status503ServiceUnavailable, 
        "Service Unavailable", 
        "One or more services are unavailable"
        );