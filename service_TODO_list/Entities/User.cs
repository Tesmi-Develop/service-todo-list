using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace service_TODO_list.Entities;

[Index(nameof(Email), IsUnique = true)]
public class User
{
    public long Id { get; set; }
    [MinLength(3), MaxLength(50)]
    public string Username { get; set; } = string.Empty;
    [MinLength(3), MaxLength(100)]
    public string Email { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<Note> Notes { get; set; } = new List<Note>();
}