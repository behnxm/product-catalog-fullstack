using Mediator;
using ProductCatalog.Application.Common.Models;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Queries.GetProducts;

public sealed class GetProductsQueryHandler(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository)
    : IQueryHandler<GetProductsQuery, PagedResult<ProductListItemResponse>>
{
    public async ValueTask<PagedResult<ProductListItemResponse>> Handle(
        GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var sortBy = string.IsNullOrWhiteSpace(query.SortBy)
            ? "newest"
            : query.SortBy.Trim().ToLowerInvariant();

        IReadOnlyCollection<Guid>? categoryIds = null;
        if (query.CategoryId.HasValue)
        {
            categoryIds = query.IncludeSubCategories
                ? await categoryRepository.GetDescendantCategoryIdsAsync(
                    query.CategoryId.Value,
                    cancellationToken)
                : [query.CategoryId.Value];
        }

        var onlyActive = query.IsActive ?? (query.OnlyActive ? true : (bool?)null);

        var (items, totalCount) = await productRepository.GetPagedAsync(
            query.Search,
            categoryIds,
            query.MinPrice,
            query.MaxPrice,
            onlyActive ?? false,
            sortBy,
            page,
            pageSize,
            isActiveFilter: onlyActive,
            cancellationToken: cancellationToken);

        var mapped = items.Select(p => p.ToListItemResponse()).ToList();

        return new PagedResult<ProductListItemResponse>(
            mapped,
            totalCount,
            page,
            pageSize);
    }
}
