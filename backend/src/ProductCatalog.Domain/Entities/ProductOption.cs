using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.Entities;

public sealed class ProductOption : BaseEntity
{
    public Guid ProductOptionGroupId { get; private set; }

    public ProductOptionGroup OptionGroup { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public PriceAdjustmentType PriceAdjustmentType { get; private set; }

    public decimal PriceAdjustmentAmount { get; private set; }

    public bool IsDefault { get; private set; }

    public int DisplayOrder { get; private set; }

    private ProductOption()
    {
    }

    private ProductOption(
        Guid productOptionGroupId,
        string name,
        PriceAdjustmentType priceAdjustmentType,
        decimal priceAdjustmentAmount,
        bool isDefault,
        int displayOrder,
        bool isActive)
    {
        ProductOptionGroupId = productOptionGroupId;
        Name = name;
        PriceAdjustmentType = priceAdjustmentType;
        PriceAdjustmentAmount = priceAdjustmentAmount;
        IsDefault = isDefault;
        DisplayOrder = displayOrder;
        IsActive = isActive;
    }

    internal static ProductOption Create(
        Guid productOptionGroupId,
        string name,
        PriceAdjustmentType priceAdjustmentType,
        decimal priceAdjustmentAmount,
        bool isDefault,
        int displayOrder,
        bool isActive = true)
    {
        var normalizedName = ValidateAndNormalize(name, priceAdjustmentType, priceAdjustmentAmount, displayOrder);
        var roundedAmount = Math.Round(priceAdjustmentAmount, 2, MidpointRounding.AwayFromZero);

        return new ProductOption(
            productOptionGroupId,
            normalizedName,
            priceAdjustmentType,
            roundedAmount,
            isDefault,
            displayOrder,
            isActive);
    }

    internal void Update(
        string name,
        PriceAdjustmentType priceAdjustmentType,
        decimal priceAdjustmentAmount,
        bool isDefault,
        int displayOrder,
        bool isActive)
    {
        var normalizedName = ValidateAndNormalize(name, priceAdjustmentType, priceAdjustmentAmount, displayOrder);

        Name = normalizedName;
        PriceAdjustmentType = priceAdjustmentType;
        PriceAdjustmentAmount = Math.Round(priceAdjustmentAmount, 2, MidpointRounding.AwayFromZero);
        IsDefault = isDefault;
        DisplayOrder = displayOrder;
        IsActive = isActive;
    }

    internal void ClearDefault() => IsDefault = false;

    public decimal CalculateDelta(decimal basePrice)
    {
        return PriceAdjustmentType switch
        {
            PriceAdjustmentType.FixedAmount => Math.Round(PriceAdjustmentAmount, 2, MidpointRounding.AwayFromZero),
            PriceAdjustmentType.Percentage => Math.Round(basePrice * (PriceAdjustmentAmount / 100m), 2, MidpointRounding.AwayFromZero),
            _ => throw new DomainValidationException($"Unsupported price adjustment type '{PriceAdjustmentType}'.")
        };
    }

    private static string ValidateAndNormalize(
        string name,
        PriceAdjustmentType priceAdjustmentType,
        decimal priceAdjustmentAmount,
        int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("Option name is required.");
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > 150)
        {
            throw new DomainValidationException("Option name cannot exceed 150 characters.");
        }

        if (!Enum.IsDefined(priceAdjustmentType))
        {
            throw new DomainValidationException("Invalid price adjustment type.");
        }

        if (priceAdjustmentType == PriceAdjustmentType.Percentage && priceAdjustmentAmount < -100m)
        {
            throw new DomainValidationException("Percentage discount cannot be less than -100%.");
        }

        if (displayOrder < 0)
        {
            throw new DomainValidationException("Display order cannot be negative.");
        }

        return trimmedName;
    }
}
