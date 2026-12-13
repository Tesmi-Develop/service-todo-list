using System.Text.Json.Serialization;
using service_TODO_list.Entities;

namespace service_TODO_list.Contracts.ReminderDTOs;

public record ReminderDto(
    long Id,
    long NoteId,
    DateTimeOffset RemindAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    ReminderStatus Status,
    DateTimeOffset CreatedAt
);