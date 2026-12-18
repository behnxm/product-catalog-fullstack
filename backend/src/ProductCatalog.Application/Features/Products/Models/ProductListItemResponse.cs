namespace ProductCatalog.Application.Features.Products.Models;

public sealed record ProductListItemResponse(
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
    int OptionGroupCount,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
