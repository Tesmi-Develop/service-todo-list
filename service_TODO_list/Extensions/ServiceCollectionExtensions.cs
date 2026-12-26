using System.Text.Json;
using System.Text.Json.Serialization;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using service_TODO_list.Data;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Messaging.Processing;
using service_TODO_list.Services;
using service_TODO_list.Utilities;
using service_TODO_list.Utilities.Correlation;

namespace service_TODO_list.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks();
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
                options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = false;
                options.JsonSerializerOptions.AllowTrailingCommas = false;
                options.JsonSerializerOptions.ReadCommentHandling = JsonCommentHandling.Disallow;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            })
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = ModelStateErrorMapper.CreateBadRequestResponse;
            });

        return services;
    }

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        return services;
    }
    
    public static IServiceCollection AddCorrelationId(this IServiceCollection services)
    {
        services.AddScoped<CorrelationIdContext>();
        services.AddScoped<ICorrelationIdProvider>(sp =>
            sp.GetRequiredService<CorrelationIdContext>());

        return services;
    }

    public static IServiceCollection AddDomainServices(this IServiceCollection services)
    {
        services.AddScoped<UserService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<NoteService>();
        services.AddScoped<ReminderService>();

        return services;
    }

    public static IServiceCollection AddMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        System.Reflection.Assembly handlerAssembly)
    {
        services.AddCorrelationId();

        services
            .AddOptions<KafkaSettings>()
            .Bind(configuration.GetSection(KafkaSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IProducer<string, string>>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<KafkaSettings>>().Value;
            var config = new ProducerConfig
            {
                BootstrapServers = settings.BootstrapServers
            };

            return new ProducerBuilder<string, string>(config).Build();
        });

        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
        services.AddSingleton<IEventProcessor, AttributedEventProcessor>();

        services.AddEventHandlers(handlerAssembly);

        services.AddHostedService<KafkaTopicInitializer>();
        services.AddHostedService<KafkaEventConsumer>();

        return services;
    }
}