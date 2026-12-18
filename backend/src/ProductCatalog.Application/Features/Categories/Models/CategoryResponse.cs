namespace ProductCatalog.Application.Features.Categories.Models;

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    int DisplayOrder,
    Guid? ParentCategoryId,
    string? ParentCategoryName,
    bool IsActive,
    int ProductCount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
