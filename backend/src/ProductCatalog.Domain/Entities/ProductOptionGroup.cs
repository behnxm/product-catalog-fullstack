using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.Entities;

public sealed class ProductOptionGroup : BaseEntity
{
    private readonly List<ProductOption> _options = [];

    public Guid ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public OptionSelectionType SelectionType { get; private set; }

    public bool IsRequired { get; private set; }

    public int DisplayOrder { get; private set; }

    public IReadOnlyCollection<ProductOption> Options => _options.AsReadOnly();

    private ProductOptionGroup()
    {
    }

    private ProductOptionGroup(
        Guid productId,
        string name,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder,
        bool isActive)
    {
        ProductId = productId;
        Name = name;
        SelectionType = selectionType;
        IsRequired = isRequired;
        DisplayOrder = displayOrder;
        IsActive = isActive;
    }

    public static ProductOptionGroup Create(
        Guid productId,
        string name,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder,
        bool isActive = true)
    {
        var normalizedName = ValidateAndNormalize(name, selectionType, displayOrder);

        return new ProductOptionGroup(
            productId,
            normalizedName,
            selectionType,
            isRequired,
            displayOrder,
            isActive);
    }

    public void Update(
        string name,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder,
        bool isActive)
    {
        var normalizedName = ValidateAndNormalize(name, selectionType, displayOrder);

        Name = normalizedName;
        SelectionType = selectionType;
        IsRequired = isRequired;
        DisplayOrder = displayOrder;
        IsActive = isActive;

        if (SelectionType == OptionSelectionType.SingleSelect)
        {
            EnforceSingleDefaultInvariant(preferredOptionId: null);
        }
    }

    public ProductOption AddOption(
        string name,
        PriceAdjustmentType adjustmentType,
        decimal adjustmentAmount,
        bool isDefault,
        int displayOrder,
        bool isActive = true)
    {
        if (SelectionType == OptionSelectionType.SingleSelect && isDefault && isActive)
        {
            foreach (var existing in _options.Where(o => !o.IsRemoved && o.IsDefault))
            {
                existing.ClearDefault();
            }
        }

        var option = ProductOption.Create(
            Id,
            name,
            adjustmentType,
            adjustmentAmount,
            isDefault,
            displayOrder,
            isActive);

        _options.Add(option);
        return option;
    }

    public ProductOption UpdateOption(
        Guid optionId,
        string name,
        PriceAdjustmentType adjustmentType,
        decimal adjustmentAmount,
        bool isDefault,
        int displayOrder,
        bool isActive)
    {
        var option = _options.FirstOrDefault(o => o.Id == optionId && !o.IsRemoved)
            ?? throw new EntityNotFoundException(nameof(ProductOption), optionId);

        if (SelectionType == OptionSelectionType.SingleSelect && isDefault && isActive)
        {
            foreach (var existing in _options.Where(o => !o.IsRemoved && o.Id != optionId && o.IsDefault))
            {
                existing.ClearDefault();
            }
        }

        option.Update(name, adjustmentType, adjustmentAmount, isDefault, displayOrder, isActive);
        return option;
    }

    public void RemoveOption(Guid optionId)
    {
        var option = _options.FirstOrDefault(o => o.Id == optionId && !o.IsRemoved);
        option?.MarkAsRemoved();
    }

    public override void MarkAsRemoved()
    {
        base.MarkAsRemoved();
        foreach (var option in _options.Where(o => !o.IsRemoved))
        {
            option.MarkAsRemoved();
        }
    }

    private void EnforceSingleDefaultInvariant(Guid? preferredOptionId)
    {
        var activeDefaults = _options
            .Where(o => !o.IsRemoved && o.IsActive && o.IsDefault)
            .OrderBy(o => o.DisplayOrder)
            .ToList();

        if (activeDefaults.Count <= 1)
        {
            return;
        }

        var keepId = preferredOptionId ?? activeDefaults[0].Id;
        foreach (var option in activeDefaults.Where(o => o.Id != keepId))
        {
            option.ClearDefault();
        }
    }

    private static string ValidateAndNormalize(
        string name,
        OptionSelectionType selectionType,
        int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("Option group name is required.");
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > 150)
        {
            throw new DomainValidationException("Option group name cannot exceed 150 characters.");
        }

        if (!Enum.IsDefined(selectionType))
        {
            throw new DomainValidationException("Invalid option selection type.");
        }

        if (displayOrder < 0)
        {
            throw new DomainValidationException("Display order cannot be negative.");
        }

        return trimmedName;
    }
}
