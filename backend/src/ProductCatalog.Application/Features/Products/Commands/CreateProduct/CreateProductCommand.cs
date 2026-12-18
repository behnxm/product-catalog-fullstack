using Mediator;
using ProductCatalog.Application.Features.Products.Models;

namespace ProductCatalog.Application.Features.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(
    string Title,
    string Description,
    decimal BasePrice,
    string Currency,
    Guid CategoryId,
    bool IsActive,
    IReadOnlyList<ProductOptionGroupInput> OptionGroups) : ICommand<ProductDetailResponse>;
