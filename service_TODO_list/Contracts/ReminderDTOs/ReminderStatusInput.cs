using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using service_TODO_list.Entities;

namespace service_TODO_list.Contracts.ReminderDTOs;

public record ReminderStatusInput(
    [Required, EnumDataType(typeof(ReminderStatus))]
    [property: JsonConverter(typeof(JsonStringEnumConverter<ReminderStatus>))]
    ReminderStatus Status
);