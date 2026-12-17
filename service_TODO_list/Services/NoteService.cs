using Microsoft.EntityFrameworkCore;
using service_TODO_list.Contracts.CategoryDTOs;
using service_TODO_list.Contracts.NoteDTOs;
using service_TODO_list.Data;
using service_TODO_list.Entities;
using service_TODO_list.Exceptions;

namespace service_TODO_list.Services;

public class NoteService(AppDbContext context)
{
    public async Task<NoteDto?> GetNote(long id, CancellationToken cancellationToken)
    {
        return await context.Notes
            .AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new NoteDto(n))
            .FirstOrDefaultAsync(cancellationToken);
    }
    
    public async Task<NoteDto> AddNote(NoteInput noteInput, CancellationToken cancellationToken)
    {
        await EnsureUserExistAsync(
            noteInput.UserId,
            cancellationToken);
        await EnsureCategoryExistsAsync(
            noteInput.CategoryId,
            cancellationToken);
        
        var newNote = new Note()
        {
            UserId = noteInput.UserId,
            CategoryId = noteInput.CategoryId,
            Title =  noteInput.Title,
            Content = noteInput.Content,
            IsPinned = noteInput.IsPinned,
        };
        
        context.Notes.Add(newNote);

        await context.SaveChangesAsync(cancellationToken);
        
        return new NoteDto(newNote);
    }
    
    public async Task<NoteDto?> RemoveNote(long id, CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note == null)
            return null;
        
        context.Notes.Remove(note);
        
        await context.SaveChangesAsync(cancellationToken);
        
        return new NoteDto(note);
    }
    
    public async Task<NoteDto?> PutNote(
        long id,
        NotePut request,
        CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note is null)
            return null;

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        note.CategoryId = request.CategoryId;
        note.Title = request.Title;
        note.Content = request.Content;
        note.IsPinned = request.IsPinned;

        await context.SaveChangesAsync(cancellationToken);

        return new NoteDto(note);
    }
    
    public async Task<NoteDto?> PatchNote(
        long id,
        NotePatch request,
        CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note is null)
            return null;

        if (request.CategoryId.HasValue)
        {
            await EnsureCategoryExistsAsync(request.CategoryId.Value, cancellationToken);
            note.CategoryId = request.CategoryId.Value;
        }

        if (request.Title is not null)
            note.Title = request.Title;

        if (request.Content is not null)
            note.Content = request.Content;

        if (request.IsPinned.HasValue)
            note.IsPinned = request.IsPinned.Value;

        await context.SaveChangesAsync(cancellationToken);

        return new NoteDto(note);
    }
    
    public async Task<NotePage> GetNotes(
        int page,
        int size,
        string sort,
        long? userId, 
        long? categoryId,
        bool? isPinned,
        string? q, 
        CancellationToken cancellationToken 
        )
    {
        if (page < 0)
        {
            throw new BadFormatException(new Dictionary<string, string>
            {
                ["page"] = "invalid page value"
            });
        }

        if (size is <= 0 or > 100)
        {
            throw new BadFormatException(new Dictionary<string, string>
            {
                ["size"] = "invalid size value"
            });
        }
        
        var query = context.Notes.AsNoTracking();
        
        if (userId.HasValue)
        {
            query = query.Where(n => n.UserId == userId.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(n => n.CategoryId == categoryId.Value);
        }
        
        if (isPinned.HasValue)
        {
            query = query.Where(n => n.IsPinned == isPinned.Value);
        }
        
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(n => 
                n.Title.ToLower().Contains(search) 
                || n.Content.ToLower().Contains(search));
        }

        query = Sort(query, sort);
        
        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(page * size)
            .Take(size)
            .Select(n => new NoteDto(n))
            .ToListAsync(cancellationToken);

        return new NotePage(items, page, size, total);
    }
    
    private async Task EnsureCategoryExistsAsync(long? categoryId, CancellationToken cancellationToken)
    {
        if (!categoryId.HasValue)
            return;

        var categoryExists = await context.Categories
            .AnyAsync(c => c.Id == categoryId.Value, cancellationToken);

        if (!categoryExists)
            throw new NotFoundException($"Category {categoryId.Value} not found.");
    }
    
    private async Task EnsureUserExistAsync(
        long userId,
        CancellationToken cancellationToken)
    {
        var userExists = await context.Users
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!userExists)
            throw new NotFoundException($"User {userId} not found.");
    }
    
    private static IQueryable<Note> Sort(IQueryable<Note> query, string? sort)
    {
        if (!string.IsNullOrWhiteSpace(sort))
        {
            var parts = sort.Split(",", StringSplitOptions.TrimEntries);
            if (parts?.Length != 2)
            {
                throw new BadFormatException(new Dictionary<string, string>
                {
                    ["sort"] = "invalid sort value"
                });
            }

            var field = parts[0].ToLower();
            var isDescending = parts[1].ToLower() switch
            {
                "desc" => true,
                "asc" => false,
                _ => throw new BadFormatException(new Dictionary<string, string>
                {
                    ["sort"] = "invalid sort value"
                })
            };

            query = OrderBy(query, field, isDescending);
        }
        else
        {
            query = query.OrderBy(n => n.Id);
        }
        
        return query;
    }
    
    private static IOrderedQueryable<Note> OrderBy(IQueryable<Note> query, string field, bool isDescending)
    {
        return field switch
        {
            "id" => isDescending ? query.OrderByDescending(c => c.Id) : query.OrderBy(c => c.Id),
            "categoryid" => isDescending ? query.OrderByDescending(c => c.CategoryId) : query.OrderBy(c => c.CategoryId),
            "userid" => isDescending ? query.OrderByDescending(c => c.UserId) : query.OrderBy(c => c.UserId),
            "ispinned" => isDescending ? query.OrderByDescending(c => c.IsPinned) : query.OrderBy(c => c.IsPinned),
            "title" => isDescending ? query.OrderByDescending(c => c.Title) : query.OrderBy(c => c.Title),
            _ => throw new BadFormatException(new Dictionary<string, string>
            {
                ["sort"] = "invalid sort value"
            })
        };
    }
}