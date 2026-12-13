using service_TODO_list.Entities;

namespace service_TODO_list.Contracts.UserDTOs;

public record UserPage(
    IReadOnlyList<UserDto> Items,
    int Page,
    int Size,
    long Total
);
    
