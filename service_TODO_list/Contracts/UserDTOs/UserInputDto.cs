using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.UserDTOs;

public record UserInputDto(
    [Required, StringLength(50, MinimumLength = 3)]
    string Username,

    [Required, StringLength(100, MinimumLength = 3), RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    string Email
);