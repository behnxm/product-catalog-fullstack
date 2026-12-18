using ProductCatalog.Application.Features.Products.Models;

namespace ProductCatalog.Api.Contracts.Products;

public sealed record UpdateProductRequest(
    string Title,
    string Description,
    decimal BasePrice,
    string Currency,
    Guid CategoryId,
    bool IsActive,
    IReadOnlyList<ProductOptionGroupInput> OptionGroups);
