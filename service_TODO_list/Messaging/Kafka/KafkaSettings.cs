using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Messaging.Kafka;

public sealed class KafkaSettings
{
    public const string SectionName = "Kafka";

    [Required(AllowEmptyStrings = false)]
    public string BootstrapServers { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Topic { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string DlqTopic { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string GroupId { get; init; } = string.Empty;
}