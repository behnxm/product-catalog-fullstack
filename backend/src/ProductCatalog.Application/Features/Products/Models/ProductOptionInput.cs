using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.Products.Models;

public sealed record ProductOptionInput(
    Guid? Id,
    string Name,
    PriceAdjustmentType PriceAdjustmentType,
    decimal PriceAdjustmentAmount,
    bool IsDefault,
    int DisplayOrder,
    bool IsActive);
