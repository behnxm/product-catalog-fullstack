using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(ProductCatalogDbContext dbContext)
    : Repository<Category>(dbContext), ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = DbContext.Categories
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.ParentCategory)
            .Include(c => c.Products)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Category?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        DbContext.Categories
            .AsSplitQuery()
            .Include(c => c.ParentCategory)
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> HasActiveChildrenAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default) =>
        DbContext.Categories.AnyAsync(c => c.ParentCategoryId == categoryId, cancellationToken);

    public Task<bool> HasActiveProductsAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default) =>
        DbContext.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);

    public Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeCategoryId = null,
        CancellationToken cancellationToken = default)
    {
        var targetSlug = Slug.Create(slug);
        var query = DbContext.Categories.Where(c => c.Slug == targetSlug);

        if (excludeCategoryId.HasValue)
        {
            query = query.Where(c => c.Id != excludeCategoryId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public async Task<HashSet<Guid>> GetDescendantCategoryIdsAsync(
        Guid rootCategoryId,
        CancellationToken cancellationToken = default)
    {
        var pairs = await DbContext.Categories
            .AsNoTracking()
            .Select(c => new { c.Id, c.ParentCategoryId })
            .ToListAsync(cancellationToken);

        var childrenByParent = pairs
            .Where(x => x.ParentCategoryId.HasValue)
            .GroupBy(x => x.ParentCategoryId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

        var result = new HashSet<Guid> { rootCategoryId };
        var queue = new Queue<Guid>();
        queue.Enqueue(rootCategoryId);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            if (!childrenByParent.TryGetValue(currentId, out var children))
            {
                continue;
            }

            foreach (var childId in children)
            {
                if (result.Add(childId))
                {
                    queue.Enqueue(childId);
                }
            }
        }

        return result;
    }

    public async Task<IReadOnlyList<Category>> GetAncestorChainAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        var allCategories = await DbContext.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        var chain = new List<Category>();
        var visited = new HashSet<Guid>();
        Guid? currentId = categoryId;

        while (currentId.HasValue &&
               visited.Add(currentId.Value) &&
               allCategories.TryGetValue(currentId.Value, out var category))
        {
            chain.Add(category);
            currentId = category.ParentCategoryId;
        }

        chain.Reverse();
        return chain;
    }
}
