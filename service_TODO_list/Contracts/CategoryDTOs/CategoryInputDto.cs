using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.CategoryDTOs;

public record CategoryInputDto(
    long UserId,

    [property: Required, StringLength(50, MinimumLength = 1)]
    string Name
);