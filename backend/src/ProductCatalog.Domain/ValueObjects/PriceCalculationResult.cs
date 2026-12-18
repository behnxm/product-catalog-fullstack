using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Domain.ValueObjects;

public sealed record OptionPriceAdjustmentDetail(
    Guid GroupId,
    string GroupName,
    Guid OptionId,
    string OptionName,
    PriceAdjustmentType AdjustmentType,
    decimal AdjustmentAmount,
    decimal ComputedDelta);

public sealed record PriceCalculationResult(
    Guid ProductId,
    decimal BasePrice,
    string Currency,
    IReadOnlyList<OptionPriceAdjustmentDetail> AppliedOptions,
    decimal TotalAdjustment,
    decimal FinalPrice);
