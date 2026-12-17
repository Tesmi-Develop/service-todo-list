using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.NoteDTOs;

public record NotePatch(
    long? CategoryId = null,
    [StringLength(200, MinimumLength = 1)] string? Title = null,
    [MinLength(1)] string? Content = null,
    bool? IsPinned = null);