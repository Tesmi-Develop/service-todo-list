using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.ReminderDTOs;

public record ReminderInputDto(
    [property: Required]
    DateTimeOffset RemindAt
);