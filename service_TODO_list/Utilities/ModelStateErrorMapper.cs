using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using service_TODO_list.Contracts.Responses;

namespace service_TODO_list.Utilities;

public static class ModelStateErrorMapper
{
    public static IActionResult CreateBadRequestResponse(ActionContext context)
    {
        var rootParameterNames = context.ActionDescriptor.Parameters
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var shouldDropRootParameter = HasEmptyBodyError(context.ModelState) ||
                                      HasPropertyErrors(context.ModelState, rootParameterNames);

        var fields = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Where(entry => !(shouldDropRootParameter && rootParameterNames.Contains(entry.Key)))
            .ToDictionary(
                entry => NormalizeFieldName(entry.Key),
                entry => entry.Value!.Errors
                    .Select(error => NormalizeErrorMessage(error.ErrorMessage))
                    .Distinct()
                    .ToArray());

        var payload = ApiErrorResponse.BadFormat(fields);
        return new BadRequestObjectResult(payload);
    }

    private static bool HasEmptyBodyError(ModelStateDictionary modelState) =>
        modelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Any(entry =>
                string.IsNullOrWhiteSpace(entry.Key) ||
                string.Equals(entry.Key, "body", StringComparison.OrdinalIgnoreCase) ||
                entry.Value!.Errors.Any(error =>
                    error.ErrorMessage.Contains("non-empty request body", StringComparison.OrdinalIgnoreCase)));

    private static bool HasPropertyErrors(ModelStateDictionary modelState, HashSet<string> rootParameterNames) =>
        modelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Any(entry =>
                !string.IsNullOrWhiteSpace(entry.Key) &&
                !string.Equals(entry.Key, "body", StringComparison.OrdinalIgnoreCase) &&
                !rootParameterNames.Contains(entry.Key));

    private static string NormalizeFieldName(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key == "$")
            return "body";

        var trimmed = key.TrimStart('$', '.');
        var lastSegment = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? key;

        if (string.IsNullOrEmpty(lastSegment))
            return "body";

        return char.ToLowerInvariant(lastSegment[0]) + lastSegment[1..];
    }

    private static string NormalizeErrorMessage(string errorMessage)
    {
        var pathIndex = errorMessage.IndexOf(" Path:", StringComparison.Ordinal);
        if (pathIndex >= 0)
            errorMessage = errorMessage[..pathIndex];

        if (errorMessage.StartsWith("The JSON property ", StringComparison.Ordinal) &&
            errorMessage.Contains("could not be mapped to any .NET member", StringComparison.Ordinal))
            return "Unknown field";

        if (errorMessage.Contains("trailing comma", StringComparison.OrdinalIgnoreCase))
            return "Trailing comma is not allowed";

        if (errorMessage.StartsWith("The JSON value could not be converted", StringComparison.Ordinal))
            return "Invalid value format";

        return errorMessage;
    }
}