using service_TODO_list.Middleware;

namespace service_TODO_list.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseExceptionHandling(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        
        return app;
    }
}