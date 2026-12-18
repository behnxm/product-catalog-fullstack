using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.Products.Models;

public sealed record AppliedOptionAdjustmentResponse(
    Guid GroupId,
    string GroupName,
    Guid OptionId,
    string OptionName,
    PriceAdjustmentType AdjustmentType,
    decimal AdjustmentAmount,
    decimal ComputedDelta);

public sealed record CalculateProductPriceResponse(
    Guid ProductId,
    decimal BasePrice,
    string Currency,
    IReadOnlyList<AppliedOptionAdjustmentResponse> AppliedOptions,
    decimal TotalAdjustment,
    decimal FinalPrice);
