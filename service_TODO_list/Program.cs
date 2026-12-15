using System.Reflection;
using Confluent.Kafka;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using service_TODO_list.Contracts;
using service_TODO_list.Data;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Messaging.Processing;
using service_TODO_list.Middleware;
using service_TODO_list.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var fields = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(error => error.ErrorMessage)
                        .ToArray());

            var payload = new BadFormatResponse(
                Status: StatusCodes.Status400BadRequest,
                Error: "Bad Request",
                Message: "Check request fields",
                Fields: fields
            );

            return new BadRequestObjectResult(payload);
        };
    });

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
