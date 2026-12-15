namespace service_TODO_list.Entities;

public class Reminder
{
    public long Id { get; set; }
    public long NoteId { get; set; }
    public DateTimeOffset RemindAt { get; set; }
    public ReminderStatus Status { get; set; } = ReminderStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }

    public Note Note { get; set; } = null!;
}