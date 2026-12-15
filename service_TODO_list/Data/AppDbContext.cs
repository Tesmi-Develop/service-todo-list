using Microsoft.EntityFrameworkCore;
using service_TODO_list.Entities;

namespace service_TODO_list.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Note>() 
            .HasOne(o => o.Category)     
            .WithMany(u => u.Notes) 
            .HasForeignKey(o => o.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Reminder>()
            .Property(r => r.Status)
            .HasConversion<string>();
    }
}