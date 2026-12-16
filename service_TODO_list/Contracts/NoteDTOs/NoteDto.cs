using service_TODO_list.Entities;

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
)
{
    public NoteDto(Note note) : this(
        note.Id, 
        note.UserId,
        note.CategoryId,
        note.Title, 
        note.Content,
        note.IsPinned, 
        note.CreatedAt, 
        note.UpdatedAt
    )
    {
    }
};