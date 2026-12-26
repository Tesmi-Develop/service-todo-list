using Microsoft.EntityFrameworkCore;
using service_TODO_list.Contracts.CategoryDTOs;
using service_TODO_list.Data;
using service_TODO_list.Entities;
using service_TODO_list.Exceptions;
using service_TODO_list.Messaging.Events;
using service_TODO_list.Messaging.Kafka;
using service_TODO_list.Utilities.Correlation;

namespace service_TODO_list.Services;

public class CategoryService(
    AppDbContext context,
    IEventPublisher eventPublisher,
    ICorrelationIdProvider correlationIdProvider)
{
    public async Task<CategoryDto> GetCategory(long id, CancellationToken cancellationToken)
    {
        var category = await context.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto(c.Id, c.UserId, c.Name))
            .FirstOrDefaultAsync(cancellationToken);

        return category ?? throw new NotFoundException();
    }

    public async Task<CategoryDto> AddCategory(CategoryInput categoryInput, CancellationToken cancellationToken)
    {
        var isNotUnique = await context.Categories
            .AnyAsync(c => c.Name == categoryInput.Name, cancellationToken);

        if (isNotUnique)
            throw new ConflictException("Category with that name already exists");

        var newCategory = new Category
        {
            Name = categoryInput.Name,
            UserId = categoryInput.UserId
        };

        context.Categories.Add(newCategory);
        await context.SaveChangesAsync(cancellationToken);

        var categoryCreated = new CategoryCreatedEvent(
            EventId: Guid.NewGuid(),
            CategoryId: newCategory.Id,
            UserId: newCategory.UserId,
            Name: newCategory.Name,
            CorrelationId: correlationIdProvider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(categoryCreated, cancellationToken);

        return new CategoryDto(newCategory.Id, newCategory.UserId, newCategory.Name);
    }

    public async Task<CategoryDto> RemoveCategory(long id, CancellationToken cancellationToken)
    {
        var category = await context.Categories
            .Where(c => c.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (category == null)
            throw new NotFoundException();

        context.Categories.Remove(category);
        await context.SaveChangesAsync(cancellationToken);

        var categoryDeleted = new CategoryDeletedEvent(
            EventId: Guid.NewGuid(),
            CategoryId: category.Id,
            UserId: category.UserId,
            CorrelationId: correlationIdProvider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(categoryDeleted, cancellationToken);

        return new CategoryDto(category.Id, category.UserId, category.Name);
    }

    public async Task<CategoryDto> PutCategory(long id, CategoryName categoryName, CancellationToken cancellationToken)
    {
        var category = await context.Categories
            .Where(c => c.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (category == null)
            throw new NotFoundException();

        var isNotUnique = await context.Categories
            .AnyAsync(c => c.Name == categoryName.Name && c.Id != id, cancellationToken);

        if (isNotUnique)
            throw new ConflictException("Category with that name already exists");

        category.Name = categoryName.Name;
        await context.SaveChangesAsync(cancellationToken);

        var categoryUpdated = new CategoryUpdatedEvent(
            EventId: Guid.NewGuid(),
            CategoryId: category.Id,
            UserId: category.UserId,
            Name: category.Name,
            CorrelationId: correlationIdProvider.CorrelationId,
            OccurredAtUtc: DateTime.UtcNow);

        await eventPublisher.PublishAsync(categoryUpdated, cancellationToken);

        return new CategoryDto(category.Id, category.UserId, category.Name);
    }

    public async Task<CategoryPage> GetCategories(
        int page,
        int size,
        string? sort,
        long? userId,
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

        var query = context.Categories.AsNoTracking();

        if (userId.HasValue)
            query = query.Where(c => c.UserId == userId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(search));
        }

        query = Sort(query, sort);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(page * size)
            .Take(size)
            .Select(c => new CategoryDto(c.Id, c.UserId, c.Name))
            .ToListAsync(cancellationToken);

        return new CategoryPage(items, page, size, total);
    }

    private static IQueryable<Category> Sort(IQueryable<Category> query, string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
            return query.OrderBy(c => c.Id);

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

    private static IOrderedQueryable<Category> OrderBy(IQueryable<Category> query, string field, bool isDescending)
    {
        return field switch
        {
            "id" => isDescending ? query.OrderByDescending(c => c.Id) : query.OrderBy(c => c.Id),
            "name" => isDescending ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name),
            "userid" => isDescending ? query.OrderByDescending(c => c.UserId) : query.OrderBy(c => c.UserId),
            _ => throw new BadFormatException(new Dictionary<string, string>
            {
                ["sort"] = "invalid sort value"
            })
        };
    }
}