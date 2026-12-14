using Microsoft.EntityFrameworkCore;
using Npgsql;
using service_TODO_list.Contracts.UserDTOs;
using service_TODO_list.Data;
using service_TODO_list.Entities;
using service_TODO_list.Exceptions;

namespace service_TODO_list.Services;

public class UserService(AppDbContext context)
{
    public async Task<UserDto?> GetUser(long id, CancellationToken cancellationToken)
    {
        return await context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserDto(u.Id, u.Username, u.Email, u.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }
    
    public async Task<UserDto> AddUser(UserInputDto userInputDto, CancellationToken cancellationToken)
    {
        var emailExists = await context.Users
            .Where(u => u.Email == userInputDto.Email)
            .AnyAsync(cancellationToken);
        
        if (emailExists)
        {
            throw CreateEmailAlreadyExistsException();
        }
        
        var newUser = new User
        {
            Username = userInputDto.Username, Email = userInputDto.Email, CreatedAt = DateTimeOffset.UtcNow
        };
        
        context.Users.Add(newUser);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw CreateEmailAlreadyExistsException();
        }
        
        return new UserDto(newUser.Id, newUser.Username, newUser.Email, newUser.CreatedAt);
    }

    private static EmailAlreadyExistsException CreateEmailAlreadyExistsException() =>
        new EmailAlreadyExistsException(
            "Email already exists",
            StatusCodes.Status409Conflict,
            "Email Taken",
            new Dictionary<string, string>
            {
                ["email"] = "Email is already taken",
            }
        );
}