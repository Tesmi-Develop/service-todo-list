
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Options;

namespace service_TODO_list.Messaging.Kafka;

public sealed class KafkaTopicInitializer : IHostedService
{
    private readonly KafkaSettings _settings;
    private readonly ILogger<KafkaTopicInitializer> _logger;

    public KafkaTopicInitializer(
        IOptions<KafkaSettings> options,
        ILogger<KafkaTopicInitializer> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var adminClient = new AdminClientBuilder(
            new AdminClientConfig
            {
                BootstrapServers = _settings.BootstrapServers
            })
            .Build();

        var topics = new[]
        {
            _settings.Topic,
            _settings.DlqTopic
        }
        .Distinct()
        .Select(topic => new TopicSpecification
        {
            Name = topic,
            NumPartitions = 1,
            ReplicationFactor = 1
        })
        .ToArray();

        const int maxAttempts = 10;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await adminClient.CreateTopicsAsync(topics);

                _logger.LogInformation(
                    "Kafka topics successfully created: {Topics}",
                    string.Join(", ", topics.Select(t => t.Name)));

                return;
            }
            catch (CreateTopicsException ex)
                when (ex.Results.All(result =>
                    result.Error.Code == ErrorCode.TopicAlreadyExists))
            {
                _logger.LogInformation(
                    "Kafka topics already exist: {Topics}",
                    string.Join(", ", topics.Select(t => t.Name)));

                return;
            }
            catch (KafkaException ex) when (attempt < maxAttempts)
            {
                _logger.LogWarning(
                    ex,
                    "Kafka is not ready. Attempt {Attempt}/{MaxAttempts}",
                    attempt,
                    maxAttempts);

                await Task.Delay(
                    TimeSpan.FromSeconds(2),
                    cancellationToken);
            }
        }

        throw new InvalidOperationException(
            "Unable to initialize Kafka topics.");
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
