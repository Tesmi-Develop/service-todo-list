using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.NoteDTOs;

public record NotePatch(
    long? CategoryId,
    [Required, StringLength(200, MinimumLength = 1)]
    string Title,
    [Required, StringLength(3000, MinimumLength = 1)]
    string Content,
    [Required]
    bool IsPinned);