using service_TODO_list.Contracts.CategoryDTOs;

namespace service_TODO_list.Contracts.ReminderDTOs;

public record CategoryPage(
    IReadOnlyList<CategoryDto> Items,
    int Page,
    int Size,
    long Total
);
    
