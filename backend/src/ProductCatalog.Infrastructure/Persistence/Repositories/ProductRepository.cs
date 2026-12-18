using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(ProductCatalogDbContext dbContext)
    : Repository<Product>(dbContext), IProductRepository
{
    public async Task<Product?> GetByIdWithOptionsAsync(
        Guid id,
        bool asTracking = false,
        CancellationToken cancellationToken = default)
    {
        // Split the nested OptionGroups -> Options graph across separate SQL queries
        // to avoid Cartesian row explosion on multi-collection joins.
        var query = DbContext.Products
            .Include(p => p.Category)
            .Include(p => p.OptionGroups)
            .ThenInclude(g => g.Options)
            .AsSplitQuery();

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var targetSlug = Slug.Create(slug);
        var query = DbContext.Products.Where(p => p.Slug == targetSlug);

        if (excludeProductId.HasValue)
        {
            query = query.Where(p => p.Id != excludeProductId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string? search,
        IReadOnlyCollection<Guid>? categoryIds,
        decimal? minPrice,
        decimal? maxPrice,
        bool onlyActive,
        string sortBy,
        int page,
        int pageSize,
        bool? isActiveFilter = null,
        CancellationToken cancellationToken = default)
    {
        // AsNoTracking + AsSplitQuery keeps read-only catalog pages fast and avoids Cartesian joins.
        var query = DbContext.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Category)
            .Include(p => p.OptionGroups)
            .ThenInclude(g => g.Options)
            .AsQueryable();

        if (isActiveFilter.HasValue)
        {
            query = query.Where(p => p.IsActive == isActiveFilter.Value);
        }
        else if (onlyActive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (categoryIds is { Count: > 0 })
        {
            query = query.Where(p => categoryIds.Contains(p.CategoryId));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Description.Contains(term));
        }

        if (minPrice.HasValue)
        {
            query = query.Where(p => p.BasePrice.Amount >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.BasePrice.Amount <= maxPrice.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = sortBy switch
        {
            "price_asc" => query.OrderBy(p => p.BasePrice.Amount).ThenBy(p => p.Title),
            "price_desc" => query.OrderByDescending(p => p.BasePrice.Amount).ThenBy(p => p.Title),
            "title_asc" => query.OrderBy(p => p.Title),
            _ => query.OrderByDescending(p => p.CreatedAtUtc).ThenBy(p => p.Title)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
