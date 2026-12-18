using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Domain.Interfaces;

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<Category>> GetAllAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<Category?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveChildrenAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveProductsAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeCategoryId = null,
        CancellationToken cancellationToken = default);

    Task<HashSet<Guid>> GetDescendantCategoryIdsAsync(
        Guid rootCategoryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetAncestorChainAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);
}
