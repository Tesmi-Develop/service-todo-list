namespace service_TODO_list.Contracts.NoteDTOs;

public record NoteDto(
    long Id,
    long UserId,
    long? CategoryId,
    string Title,
    string Content,
    bool IsPinned,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);