using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Contracts.CategoryDTOs;

public record NoteInput(
    [Required]
    long UserId,
    long? CategoryId,
    [Required, StringLength(200, MinimumLength = 1)]
    string Title,
    [Required, StringLength(3000, MinimumLength = 1)]
    string Content,
    bool IsPinned = false
);