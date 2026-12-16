using Microsoft.EntityFrameworkCore;
using Npgsql;
using service_TODO_list.Contracts.CategoryDTOs;
using service_TODO_list.Contracts.NoteDTOs;
using service_TODO_list.Contracts.NoteDTOs;
using service_TODO_list.Contracts.UserDTOs;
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
        {
            return null;
        }
        
        context.Notes.Remove(note);
        
        await context.SaveChangesAsync(cancellationToken);
        
        return new NoteDto(note);
    }
    
    public async Task<NoteDto?> PutNote(long id, NoteInput noteInput, CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note == null)
        {
            return null;
        }
        
        note.UserId = noteInput.UserId;
        if (noteInput.CategoryId is not null)
        {
            note.CategoryId = noteInput.CategoryId.Value;
        }
        note.Title = noteInput.Title;
        note.Content = noteInput.Content;
        note.IsPinned = noteInput.IsPinned;
        
        await context.SaveChangesAsync(cancellationToken);
        
        return new NoteDto(note);
    }
    
    public async Task<NoteDto?> PatchNote(long id, NotePatch notePatch, CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .Where(n => n.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (note == null)
        {
            return null;
        }
        
        if (notePatch.CategoryId is not null)
        {
            note.CategoryId = notePatch.CategoryId.Value;
        }
        note.Title = notePatch.Title;
        note.Content = notePatch.Content;
        note.IsPinned = notePatch.IsPinned;
        
        await context.SaveChangesAsync(cancellationToken);
        
        return new NoteDto(note);
    }
    
    public async Task<NotePage> GetNotes(
        int page,
        int size,
        string? sort,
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

        if (size is <= 0 or > 150)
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