namespace service_TODO_list.Contracts.UserDTOs;

public record UserDto(
    long Id,
    string Username,
    string Email,
    DateTimeOffset CreatedAt
);