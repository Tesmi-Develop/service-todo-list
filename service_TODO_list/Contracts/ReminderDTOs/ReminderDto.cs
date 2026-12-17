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
)
{
    public ReminderDto(Reminder reminder) 
        : this (
            reminder.Id, 
            reminder.NoteId,
            reminder.RemindAt,
            reminder.Status, 
            reminder.CreatedAt)
    {}
}