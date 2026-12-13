namespace service_TODO_list.Contracts.NoteDTOs;

public record NotePage(
    IReadOnlyList<NoteDto> Items,
    int Page,
    int Size,
    long Total
);