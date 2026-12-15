using System.Reflection;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using service_TODO_list.Contracts;
using service_TODO_list.Contracts.Responses;
using service_TODO_list.Data;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Messaging.Processing;
using service_TODO_list.Messaging.Processing.Handlers;
using service_TODO_list.Middleware;
using service_TODO_list.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var rootParameterNames = context.ActionDescriptor.Parameters
                .Select(p => p.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var hasNestedPropertyErrors = context.ModelState.Keys
                .Any(k => !string.IsNullOrWhiteSpace(k) && !rootParameterNames.Contains(k));

            var fields = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Where(entry => !(hasNestedPropertyErrors && rootParameterNames.Contains(entry.Key)))
                .ToDictionary(
                    entry => NormalizeFieldName(entry.Key),
                    entry => entry.Value!.Errors
                        .Select(error => NormalizeErrorMessage(error.ErrorMessage))
                        .Distinct()
                        .ToArray());

            var payload = ApiErrorResponse.BadFormat(fields);
            return new BadRequestObjectResult(payload);
        };
    });

static bool IsRootParameterKey(string key, ActionContext context)
{
    return context.ActionDescriptor.Parameters.Any(p =>
        string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
}

static string NormalizeFieldName(string key)
{
    var trimmed = key.TrimStart('$', '.');
    var lastSegment = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? key;

    return string.IsNullOrEmpty(lastSegment)
        ? lastSegment
        : char.ToLowerInvariant(lastSegment[0]) + lastSegment[1..];
}

static string NormalizeErrorMessage(string errorMessage)
{
    var pathIndex = errorMessage.IndexOf(" Path:", StringComparison.Ordinal);
    if (pathIndex >= 0)
    {
        errorMessage = errorMessage[..pathIndex];
    }

    if (errorMessage.StartsWith("The JSON value could not be converted", StringComparison.Ordinal))
    {
        return "Invalid value format";
    }

    return errorMessage;
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<UserService>();

builder.Services
    .AddOptions<KafkaSettings>()
    .Bind(builder.Configuration.GetSection(KafkaSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IProducer<string, string>>(sp =>
{
    var settings = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<KafkaSettings>>().Value;
    var config = new ProducerConfig
    {
        BootstrapServers = settings.BootstrapServers
    };

    return new ProducerBuilder<string, string>(config).Build();
});

builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
builder.Services.AddSingleton<IEventProcessor, AttributedEventProcessor>();

RegisterEventHandlers(builder.Services, typeof(Program).Assembly);

builder.Services.AddHostedService<KafkaTopicInitializer>();
builder.Services.AddHostedService<KafkaEventConsumer>();

var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
return;

static void RegisterEventHandlers(IServiceCollection services, Assembly assembly)
{
    foreach (var handlerType in assembly.GetTypes())
    {
        if (handlerType.IsAbstract || handlerType.IsInterface)
            continue;

        if (handlerType.GetCustomAttribute<HandlesEventTypeAttribute>(inherit: false) is null)
            continue;

        var handlerInterface = handlerType.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>));

        if (handlerInterface is not null)
        {
            services.AddScoped(handlerInterface, handlerType);
        }
    }
}
