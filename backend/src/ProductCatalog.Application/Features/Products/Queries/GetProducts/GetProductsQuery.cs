using Mediator;
using ProductCatalog.Application.Common.Models;
using ProductCatalog.Application.Features.Products.Models;

namespace ProductCatalog.Application.Features.Products.Queries.GetProducts;

public sealed record GetProductsQuery(
    string? Search = null,
    Guid? CategoryId = null,
    bool IncludeSubCategories = true,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool OnlyActive = true,
    string SortBy = "newest",
    int Page = 1,
    int PageSize = 12,
    bool? IsActive = null) : IQuery<PagedResult<ProductListItemResponse>>;
