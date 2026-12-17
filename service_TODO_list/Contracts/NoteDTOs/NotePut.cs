using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.NoteDTOs;

public sealed record NotePut(
    long? CategoryId,
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    [Required, MinLength(1)] string Content,
    bool IsPinned
);