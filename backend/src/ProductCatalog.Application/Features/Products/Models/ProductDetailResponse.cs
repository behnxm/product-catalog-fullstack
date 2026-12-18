using ProductCatalog.Application.Features.Categories.Models;

namespace ProductCatalog.Application.Features.Products.Models;

public sealed record ProductDetailResponse(
    Guid Id,
    string Title,
    string Slug,
    string Description,
    decimal BasePrice,
    string Currency,
    decimal MinPrice,
    decimal MaxPrice,
    Guid CategoryId,
    string CategoryName,
    IReadOnlyList<CategoryBreadcrumbResponse> CategoryBreadcrumbs,
    IReadOnlyList<ProductOptionGroupResponse> OptionGroups,
    IReadOnlyList<Guid> DefaultOptionIds,
    CalculateProductPriceResponse DefaultCalculatedPrice,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
