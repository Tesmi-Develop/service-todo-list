using Microsoft.EntityFrameworkCore;
using service_TODO_list.Contracts.NoteDTOs;
using service_TODO_list.Data;
using service_TODO_list.Entities;
using service_TODO_list.Exceptions;
using service_TODO_list.Messaging.Events;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Utilities.Correlation;

namespace service_TODO_list.Services;

public class NoteService(
    AppDbContext context,
    IEventPublisher eventPublisher,
    ICorrelationIdProvider provider)
{
    public async Task<NoteDto> GetNote(long id, CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new NoteDto(n))
            .FirstOrDefaultAsync(cancellationToken);

        return note ?? throw new NotFoundException();
    }

    public async Task<NoteDto> AddNote(NoteInput noteInput, CancellationToken cancellationToken)
    {
        await EnsureUserExistAsync(noteInput.UserId, cancellationToken);
        await EnsureCategoryExistsAsync(noteInput.CategoryId, cancellationToken);

        var newNote = new Note
        {
            UserId = noteInput.UserId,
            CategoryId = noteInput.CategoryId,
            Title = noteInput.Title,
            Content = noteInput.Content,
            IsPinned = noteInput.IsPinned
        };

        context.Notes.Add(newNote);
        await context.SaveChangesAsync(cancellationToken);

        var noteCreated = new NoteCreatedEvent(
            EventId: Guid.NewGuid(),
            NoteId: newNote.Id,
            UserId: newNote.UserId,
            CategoryId: newNote.CategoryId,
            Title: newNote.Title,
            IsPinned: newNote.IsPinned,
            CorrelationId: provider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(noteCreated, cancellationToken);

        return new NoteDto(newNote);
    }

    public async Task<NoteDto> RemoveNote(long id, CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note is null)
            throw new NotFoundException();

        context.Notes.Remove(note);
        await context.SaveChangesAsync(cancellationToken);

        var noteDeleted = new NoteDeletedEvent(
            EventId: Guid.NewGuid(),
            NoteId: note.Id,
            UserId: note.UserId,
            CorrelationId: provider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(noteDeleted, cancellationToken);

        return new NoteDto(note);
    }

    public async Task<NoteDto?> PutNote(
        long id,
        NotePut notePut,
        CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note is null)
            throw new NotFoundException();

        await EnsureCategoryExistsAsync(notePut.CategoryId, cancellationToken);

        note.CategoryId = notePut.CategoryId;
        note.Title = notePut.Title;
        note.Content = notePut.Content;
        note.IsPinned = notePut.IsPinned;

        await context.SaveChangesAsync(cancellationToken);

        var noteUpdated = new NoteUpdatedEvent(
            EventId: Guid.NewGuid(),
            NoteId: note.Id,
            UserId: note.UserId,
            CategoryId: note.CategoryId,
            Title: note.Title,
            IsPinned: note.IsPinned,
            CorrelationId: provider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(noteUpdated, cancellationToken);

        return new NoteDto(note);
    }

    public async Task<NoteDto> PatchNote(long id, NotePatch notePatch, CancellationToken cancellationToken)
    {
        var note = await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (note is null)
            throw new NotFoundException();

        if (notePatch.CategoryId is not null)
        {
            await EnsureCategoryExistsAsync(notePatch.CategoryId.Value, cancellationToken);
            note.CategoryId = notePatch.CategoryId.Value;
        }

        if (notePatch.Title is not null)
            note.Title = notePatch.Title;

        if (notePatch.Content is not null)
            note.Content = notePatch.Content;

        if (notePatch.IsPinned.HasValue)
            note.IsPinned = notePatch.IsPinned.Value;

        await context.SaveChangesAsync(cancellationToken);

        var notePatched = new NotePatchedEvent(
            EventId: Guid.NewGuid(),
            NoteId: note.Id,
            UserId: note.UserId,
            CategoryId: notePatch.CategoryId,
            Title: notePatch.Title,
            IsPinned: notePatch.IsPinned,
            CorrelationId: provider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(notePatched, cancellationToken);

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
        CancellationToken cancellationToken)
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
            query = query.Where(n => n.UserId == userId.Value);

        if (categoryId.HasValue)
            query = query.Where(n => n.CategoryId == categoryId.Value);

        if (isPinned.HasValue)
            query = query.Where(n => n.IsPinned == isPinned.Value);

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
            throw new NotFoundException();
    }

    private async Task EnsureUserExistAsync(long userId, CancellationToken cancellationToken)
    {
        var userExists = await context.Users
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!userExists)
            throw new NotFoundException();
    }

    private static IQueryable<Note> Sort(IQueryable<Note> query, string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
            return query.OrderBy(n => n.Id);

        var parts = sort.Split(",", StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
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

        return OrderBy(query, field, isDescending);
    }

    private static IOrderedQueryable<Note> OrderBy(IQueryable<Note> query, string field, bool isDescending)
    {
        return field switch
        {
            "id" => isDescending ? query.OrderByDescending(n => n.Id) : query.OrderBy(n => n.Id),
            "categoryid" => isDescending ? query.OrderByDescending(n => n.CategoryId) : query.OrderBy(n => n.CategoryId),
            "userid" => isDescending ? query.OrderByDescending(n => n.UserId) : query.OrderBy(n => n.UserId),
            "ispinned" => isDescending ? query.OrderByDescending(n => n.IsPinned) : query.OrderBy(n => n.IsPinned),
            "title" => isDescending ? query.OrderByDescending(n => n.Title) : query.OrderBy(n => n.Title),
            _ => throw new BadFormatException(new Dictionary<string, string>
            {
                ["sort"] = "invalid sort value"
            })
        };
    }
}