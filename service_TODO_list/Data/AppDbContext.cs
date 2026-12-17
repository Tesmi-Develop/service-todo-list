using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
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
            .HasOne(note => note.Category)
            .WithMany(category => category.Notes)
            .HasForeignKey(note => note.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Reminder>()
            .Property(reminder => reminder.Status)
            .HasConversion(CreateReminderStatusConverter());
    }

    private static ValueConverter<ReminderStatus, string> CreateReminderStatusConverter() =>
        new(
            status => ToDbValue(status),
            value => FromDbValue(value));

    private static string ToDbValue(ReminderStatus status)
    {
        var name = Enum.GetName(status) ?? status.ToString();
        return name.ToUpperInvariant();
    }

    private static ReminderStatus FromDbValue(string value) =>
        Enum.Parse<ReminderStatus>(value, ignoreCase: true);
}