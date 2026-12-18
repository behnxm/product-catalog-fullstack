namespace ProductCatalog.Application.Features.Categories.Models;

public sealed record CategoryTreeNodeResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    int DisplayOrder,
    Guid? ParentCategoryId,
    bool IsActive,
    int ProductCount,
    int TotalProductCount,
    IReadOnlyList<CategoryTreeNodeResponse> Children);
