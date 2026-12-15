using service_TODO_list.Contracts.ReminderDTOs;

namespace service_TODO_list.Contracts.NoteDTOs;

public record NoteDetailDto(
    long Id,
    long UserId,
    long? CategoryId,
    string Title,
    string Content,
    bool IsPinned,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ReminderDto> Reminders
);