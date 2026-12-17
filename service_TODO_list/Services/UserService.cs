using Microsoft.EntityFrameworkCore;
using Npgsql;
using service_TODO_list.Contracts.UserDTOs;
using service_TODO_list.Data;
using service_TODO_list.Entities;
using service_TODO_list.Exceptions;

namespace service_TODO_list.Services;

public class UserService(AppDbContext context)
{
    public async Task<UserDto> GetUser(long id, CancellationToken cancellationToken)
    {
        var user = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserDto(u.Id, u.Username, u.Email, u.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return user ?? throw new NotFoundException();
    }
    
    public async Task<UserDto> AddUser(UserInput userInput, CancellationToken cancellationToken)
    {
        var emailExists = await context.Users
            .Where(u => u.Email == userInput.Email)
            .AnyAsync(cancellationToken);
        
        if (emailExists)
        {
            throw new ConflictException("Email already exists");
        }
        
        var newUser = new User
        {
            Username = userInput.Username.Trim(), 
            Email = userInput.Email.Trim(), 
            CreatedAt = DateTimeOffset.UtcNow
        };
        
        context.Users.Add(newUser);
        
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when
            (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Email already exists");
        }
        
        return new UserDto(newUser.Id, newUser.Username, newUser.Email, newUser.CreatedAt);
    }
}