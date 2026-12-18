namespace ProductCatalog.Api.Contracts.Categories;

public sealed record UpdateCategoryRequest(
    string Name,
    string? Description,
    Guid? ParentCategoryId,
    int DisplayOrder = 0,
    bool IsActive = true);
