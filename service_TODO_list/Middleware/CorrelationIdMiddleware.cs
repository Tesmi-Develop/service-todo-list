using service_TODO_list.Utilities.Correlation;

namespace service_TODO_list.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context, CorrelationIdContext correlationContext)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers);

        correlationContext.CorrelationId = correlationId;
        context.Items[HeaderName] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using var logScope = context.RequestServices
            .GetRequiredService<ILogger<CorrelationIdMiddleware>>()
            .BeginScope(new Dictionary<string, object>
            {
                ["CorrelationId"] = correlationId
            });

        await next(context);
    }

    private static string ResolveCorrelationId(IHeaderDictionary headers)
    {
        if (headers.TryGetValue(HeaderName, out var values) &&
            CorrelationIdGenerator.TryNormalize(values, out var normalized))
        {
            return normalized;
        }

        return CorrelationIdGenerator.Generate();
    }
}