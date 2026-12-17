using System.Text;
using Confluent.Kafka;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using service_TODO_list.Data;
using service_TODO_list.Messaging.Kafka;
using Testcontainers.PostgreSql;
using Xunit.Abstractions;

namespace service_TODO_list.Tests;

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("todo_list_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        var connectionString = _postgresContainer.GetConnectionString();

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureAppConfiguration((_, configBuilder) =>
                {
                    configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = connectionString,
                        [$"{KafkaSettings.SectionName}:{nameof(KafkaSettings.BootstrapServers)}"] = "localhost:9092",
                        [$"{KafkaSettings.SectionName}:{nameof(KafkaSettings.Topic)}"] = "todo-events-test",
                        [$"{KafkaSettings.SectionName}:{nameof(KafkaSettings.DlqTopic)}"] = "todo-events-dlq-test",
                        [$"{KafkaSettings.SectionName}:{nameof(KafkaSettings.GroupId)}"] = "todo-service-tests"
                    });
                });

                builder.ConfigureTestServices(services =>
                {
                    RemoveHostedService<KafkaTopicInitializer>(services);
                    RemoveHostedService<KafkaEventConsumer>(services);

                    var producerDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IProducer<string, string>));
                    if (producerDescriptor is not null)
                        services.Remove(producerDescriptor);

                    services.AddSingleton<IProducer<string, string>, NoOpKafkaProducer>();
                });
            });

        await using var scope = Factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public static string FormatExchange(
        HttpRequestMessage request,
        string? requestBody,
        HttpResponseMessage response,
        string responseBody)
    {
        var sb = new StringBuilder();
        sb.AppendLine("--- REQUEST ---");
        sb.AppendLine($"{request.Method} {request.RequestUri}");

        if (request.Content is not null)
        {
            sb.AppendLine($"Content-Type: {request.Content.Headers.ContentType}");
            sb.AppendLine("Body:");
            sb.AppendLine(string.IsNullOrEmpty(requestBody) ? "<empty>" : requestBody);
        }
        else
        {
            sb.AppendLine("Body: <none>");
        }

        sb.AppendLine("--- RESPONSE ---");
        sb.AppendLine($"Status: {(int)response.StatusCode} ({response.StatusCode})");
        sb.AppendLine($"Content-Type: {response.Content.Headers.ContentType}");
        sb.AppendLine("Body:");
        sb.AppendLine(string.IsNullOrEmpty(responseBody) ? "<empty>" : responseBody);

        return sb.ToString().TrimEnd();
    }

    public static async Task LogExchangeAsync(
        ITestOutputHelper output,
        HttpRequestMessage request,
        string? requestBody,
        HttpResponseMessage response)
    {
        var responseBody = await response.Content.ReadAsStringAsync();
        output.WriteLine(FormatExchange(request, requestBody, response, responseBody));
    }
    
    public async Task ResetDatabaseAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        const string sql = """
                           DO $$
                           DECLARE
                               tables_to_truncate text;
                           BEGIN
                               SELECT string_agg(format('%I.%I', schemaname, tablename), ', ')
                               INTO tables_to_truncate
                               FROM pg_tables
                               WHERE schemaname = 'public'
                                 AND tablename <> '__EFMigrationsHistory';

                               IF tables_to_truncate IS NOT NULL THEN
                                   EXECUTE 'TRUNCATE TABLE ' || tables_to_truncate || ' RESTART IDENTITY CASCADE';
                               END IF;
                           END $$;
                           """;

        await dbContext.Database.ExecuteSqlRawAsync(sql);
    }
    
    public async Task<NpgsqlConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new NpgsqlConnection(_postgresContainer.GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
    
    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _postgresContainer.DisposeAsync();
    }

    private static void RemoveHostedService<THostedService>(IServiceCollection services)
        where THostedService : class, IHostedService
    {
        var descriptors = services
            .Where(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(THostedService))
            .ToList();

        foreach (var descriptor in descriptors)
            services.Remove(descriptor);
    }
}