using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.Products.Models;

public sealed record ProductOptionGroupInput(
    Guid? Id,
    string Name,
    OptionSelectionType SelectionType,
    bool IsRequired,
    int DisplayOrder,
    bool IsActive,
    IReadOnlyList<ProductOptionInput> Options);
