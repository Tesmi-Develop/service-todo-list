using System.Text.Json.Serialization;

namespace service_TODO_list.Entities;

public enum ReminderStatus
{
    [JsonStringEnumMemberName("PENDING")]
    Pending,

    [JsonStringEnumMemberName("SENT")]
    Sent,

    [JsonStringEnumMemberName("COMPLETED")]
    Completed,

    [JsonStringEnumMemberName("CANCELLED")]
    Cancelled
}