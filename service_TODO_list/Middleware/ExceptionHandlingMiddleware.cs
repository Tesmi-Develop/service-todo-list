using service_TODO_list.Contracts;
using service_TODO_list.Contracts.Responses;
using service_TODO_list.Exceptions;

namespace service_TODO_list.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BadFormatException ex)
        {
            logger.LogWarning("Handled {StatusCode} ({Error}): {Message}", ex.StatusCode, ex.Error, ex.Message);
            await WriteApiErrorAsync(context, ex.StatusCode, ex.Error, ex.Message, ex.Fields);
        }
        catch (AppException ex)
        {
            logger.LogWarning("Handled {StatusCode} ({Error}): {Message}", ex.StatusCode, ex.Error, ex.Message);
            await WriteApiErrorAsync(context, ex.StatusCode, ex.Error, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteApiErrorAsync(context, StatusCodes.Status500InternalServerError, "Internal Server Error", "Внутренняя ошибка сервера");
        }
    }
    
    private static Task WriteApiErrorAsync(
        HttpContext context,
        int status,
        string error,
        string message,
        IReadOnlyDictionary<string, string[]> fields)
    {
        var body = new ApiErrorResponse(status, error, message, fields);
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsJsonAsync(body, context.RequestAborted);
    }

    private static Task WriteApiErrorAsync(
        HttpContext context,
        int status,
        string error,
        string message)
    {
        var body = new ApiErrorResponse(status, error, message);
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsJsonAsync(body, context.RequestAborted);
    }
}