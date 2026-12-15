using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using service_TODO_list.Entities;

namespace service_TODO_list.Contracts.ReminderDTOs;

public record ReminderStatusInput(
    [property: Required, JsonConverter(typeof(JsonStringEnumConverter))]
    ReminderStatus Status
);