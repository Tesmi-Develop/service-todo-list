using System.Net;
using Confluent.Kafka;

namespace service_TODO_list.Tests;

internal sealed class NoOpKafkaProducer : IProducer<string, string>
{
    public Handle Handle => throw new NotSupportedException("Kafka producer is disabled in tests.");
    public string Name => nameof(NoOpKafkaProducer);

    public Task<DeliveryResult<string, string>> ProduceAsync(
        string topic,
        Message<string, string> message,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new DeliveryResult<string, string>
        {
            Topic = topic,
            Partition = new Partition(0),
            Offset = new Offset(0),
            Status = PersistenceStatus.Persisted
        });

    public Task<DeliveryResult<string, string>> ProduceAsync(
        TopicPartition topicPartition,
        Message<string, string> message,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new DeliveryResult<string, string>
        {
            Topic = topicPartition.Topic,
            Partition = topicPartition.Partition,
            Offset = new Offset(0),
            Status = PersistenceStatus.Persisted
        });

    public void Produce(string topic, Message<string, string> message, Action<DeliveryReport<string, string>>? deliveryHandler = null)
    {
        deliveryHandler?.Invoke(new DeliveryReport<string, string>
        {
            Topic = topic,
            Partition = new Partition(0),
            Offset = new Offset(0),
            Status = PersistenceStatus.Persisted
        });
    }

    public void Produce(TopicPartition topicPartition, Message<string, string> message, Action<DeliveryReport<string, string>>? deliveryHandler = null)
    {
        deliveryHandler?.Invoke(new DeliveryReport<string, string>
        {
            Topic = topicPartition.Topic,
            Partition = topicPartition.Partition,
            Offset = new Offset(0),
            Status = PersistenceStatus.Persisted
        });
    }

    public int Poll(TimeSpan timeout) => 0;
    public int Flush(TimeSpan timeout) => 0;
    public void Flush(CancellationToken cancellationToken = default) { }
    public void InitTransactions(TimeSpan timeout) { }
    public void BeginTransaction() { }
    public void SendOffsetsToTransaction(IEnumerable<TopicPartitionOffset> offsets, IConsumerGroupMetadata groupMetadata, TimeSpan timeout) { }
    public void CommitTransaction(TimeSpan timeout) { }
    public void CommitTransaction() { }
    public void AbortTransaction(TimeSpan timeout) { }
    public void AbortTransaction() { }
    public int AddBrokers(string brokers)
    {
        return 0; 
    }
    public void SetSaslCredentials(string username, string password) { }
    public void Dispose() { }
}