using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Domain.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetByIdWithOptionsAsync(
        Guid id,
        bool asTracking = false,
        CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeProductId = null,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string? search,
        IReadOnlyCollection<Guid>? categoryIds,
        decimal? minPrice,
        decimal? maxPrice,
        bool onlyActive,
        string sortBy,
        int page,
        int pageSize,
        bool? isActiveFilter = null,
        CancellationToken cancellationToken = default);
}
