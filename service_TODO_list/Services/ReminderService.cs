using Microsoft.EntityFrameworkCore;
using service_TODO_list.Contracts.ReminderDTOs;
using service_TODO_list.Data;
using service_TODO_list.Entities;
using service_TODO_list.Exceptions;
using service_TODO_list.Messaging.Events;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Utilities.Correlation;

namespace service_TODO_list.Services;

public class ReminderService(
    AppDbContext context,
    IEventPublisher eventPublisher,
    ICorrelationIdProvider correlationIdProvider)
{
    public async Task<ReminderDto> GetReminder(long id, CancellationToken cancellationToken)
    {
        var rem = await context.Reminders
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ReminderDto(r))
            .FirstOrDefaultAsync(cancellationToken);

        return rem ?? throw new NotFoundException();
    }

    public async Task<ReminderDto> AddReminder(
        long noteId,
        ReminderInput reminderInput,
        CancellationToken cancellationToken)
    {
        var userId = await context.Notes
            .AsNoTracking()
            .Where(n => n.Id == noteId)
            .Select(n => (long?)n.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (userId is null)
            throw new NotFoundException();

        var newReminder = new Reminder
        {
            NoteId = noteId,
            RemindAt = reminderInput.RemindAt,
            Status = ReminderStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.Reminders.Add(newReminder);
        await context.SaveChangesAsync(cancellationToken);

        var reminderScheduled = new ReminderScheduledEvent(
            EventId: Guid.NewGuid(),
            ReminderId: newReminder.Id,
            NoteId: newReminder.NoteId,
            UserId: userId.Value,
            RemindAtUtc: newReminder.RemindAt.UtcDateTime,
            Status: newReminder.Status,
            CorrelationId: correlationIdProvider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(reminderScheduled, cancellationToken);

        return new ReminderDto(newReminder);
    }

    public async Task<ReminderDto> RemoveReminder(long id, CancellationToken cancellationToken)
    {
        var reminder = await context.Reminders
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reminder is null)
            throw new NotFoundException();

        var userId = await context.Notes
            .AsNoTracking()
            .Where(n => n.Id == reminder.NoteId)
            .Select(n => n.UserId)
            .FirstAsync(cancellationToken);

        context.Reminders.Remove(reminder);
        await context.SaveChangesAsync(cancellationToken);

        var reminderDeleted = new ReminderDeletedEvent(
            EventId: Guid.NewGuid(),
            ReminderId: reminder.Id,
            NoteId: reminder.NoteId,
            UserId: userId,
            CorrelationId: correlationIdProvider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(reminderDeleted, cancellationToken);

        return new ReminderDto(reminder);
    }

    public async Task<ReminderDto> ChangeReminderStatus(
        long id,
        ReminderStatusInput reminderStatusInput,
        CancellationToken cancellationToken)
    {
        var reminder = await context.Reminders
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reminder is null)
            throw new NotFoundException();

        var oldStatus = reminder.Status;
        reminder.Status = reminderStatusInput.Status;

        await context.SaveChangesAsync(cancellationToken);

        var userId = await context.Notes
            .AsNoTracking()
            .Where(n => n.Id == reminder.NoteId)
            .Select(n => n.UserId)
            .FirstAsync(cancellationToken);

        var reminderStatusChanged = new ReminderStatusChangedEvent(
            EventId: Guid.NewGuid(),
            ReminderId: reminder.Id,
            NoteId: reminder.NoteId,
            UserId: userId,
            OldStatus: oldStatus,
            NewStatus: reminder.Status,
            CorrelationId: correlationIdProvider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(reminderStatusChanged, cancellationToken);

        return new ReminderDto(reminder);
    }

    public async Task<ReminderPage> GetReminders(
        int page,
        int size,
        string? status,
        long noteId,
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

        ReminderStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ReminderStatus>(status.Trim(), ignoreCase: true, out var statusValue))
            {
                throw new BadFormatException(new Dictionary<string, string>
                {
                    ["status"] = "invalid status value"
                });
            }

            parsedStatus = statusValue;
        }

        var noteExists = await context.Notes
            .AnyAsync(n => n.Id == noteId, cancellationToken);

        if (!noteExists)
            throw new NotFoundException();

        var query = context.Reminders
            .AsNoTracking()
            .Where(r => r.NoteId == noteId);

        if (parsedStatus.HasValue)
            query = query.Where(r => r.Status == parsedStatus.Value);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(r => r.Id)
            .Skip(page * size)
            .Take(size)
            .Select(r => new ReminderDto(r))
            .ToListAsync(cancellationToken);

        return new ReminderPage(items, page, size, total);
    }
}