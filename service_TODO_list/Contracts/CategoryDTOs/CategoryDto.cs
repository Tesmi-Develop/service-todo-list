namespace service_TODO_list.Contracts.CategoryDTOs;

public record CategoryDto(
    long Id,
    long UserId,
    string Name
);