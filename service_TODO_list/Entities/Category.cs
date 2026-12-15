using System.ComponentModel.DataAnnotations;

namespace service_TODO_list.Entities;

public class Category
{
    public long Id { get; set; }
    public long UserId { get; set; }
    [MinLength(1), MaxLength(50)]
    public string Name { get; set; } = string.Empty;
    
    public ICollection<Note> Notes { get; set; } = new List<Note>();
}