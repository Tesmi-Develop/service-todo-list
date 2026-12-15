namespace service_TODO_list.Contracts.CategoryDTOs;

public record CategoryPage(
    IReadOnlyList<CategoryDto> Items,
    int Page,
    int Size,
    long Total
);
    
