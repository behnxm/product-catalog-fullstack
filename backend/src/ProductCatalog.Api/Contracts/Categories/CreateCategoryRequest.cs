namespace ProductCatalog.Api.Contracts.Categories;

public sealed record CreateCategoryRequest(
    string Name,
    string? Description,
    Guid? ParentCategoryId,
    int DisplayOrder = 0,
    bool IsActive = true);
