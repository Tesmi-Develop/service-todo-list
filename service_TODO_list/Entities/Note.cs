using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Entities;

public class Note
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? CategoryId { get; set; }
    
    [MinLength(1), MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    [MinLength(1), MaxLength(3000)]
    public string Content { get; set; } = string.Empty;
    public bool IsPinned { get; set; } = false;
    
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    
    public User User { get; set; } = null!;
    public Category? Category { get; set; }
    public ICollection<Reminder> Reminders { get; set; } = new List<Reminder>();
}