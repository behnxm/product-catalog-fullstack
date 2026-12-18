using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Domain.Entities;

public sealed class Product : BaseEntity
{
    private readonly List<ProductOptionGroup> _optionGroups = [];

    public string Title { get; private set; } = string.Empty;

    public Slug Slug { get; private set; } = null!;

    public string Description { get; private set; } = string.Empty;

    public Money BasePrice { get; private set; } = null!;

    public Guid CategoryId { get; private set; }

    public Category Category { get; private set; } = null!;

    public IReadOnlyCollection<ProductOptionGroup> OptionGroups => _optionGroups.AsReadOnly();

    private Product()
    {
    }

    private Product(
        string title,
        Slug slug,
        string description,
        Money basePrice,
        Guid categoryId,
        bool isActive)
    {
        Title = title;
        Slug = slug;
        Description = description;
        BasePrice = basePrice;
        CategoryId = categoryId;
        IsActive = isActive;
    }

    public static Product Create(
        string title,
        string description,
        Money basePrice,
        Guid categoryId,
        bool isActive = true)
    {
        var (normalizedTitle, normalizedDescription) = ValidateAndNormalize(title, description, basePrice, categoryId);
        var slug = Slug.Create(normalizedTitle);

        return new Product(
            normalizedTitle,
            slug,
            normalizedDescription,
            basePrice,
            categoryId,
            isActive);
    }

    public void UpdateDetails(
        string title,
        string description,
        Money basePrice,
        Guid categoryId,
        bool isActive)
    {
        var (normalizedTitle, normalizedDescription) = ValidateAndNormalize(title, description, basePrice, categoryId);

        Title = normalizedTitle;
        Slug = Slug.Create(normalizedTitle);
        Description = normalizedDescription;
        BasePrice = basePrice;
        CategoryId = categoryId;
        IsActive = isActive;
    }

    public ProductOptionGroup AddOptionGroup(
        string name,
        OptionSelectionType selectionType,
        bool isRequired,
        int displayOrder,
        bool isActive = true)
    {
        var group = ProductOptionGroup.Create(
            Id,
            name,
            selectionType,
            isRequired,
            displayOrder,
            isActive);

        _optionGroups.Add(group);
        return group;
    }

    public void RemoveOptionGroup(Guid optionGroupId)
    {
        var group = _optionGroups.FirstOrDefault(g => g.Id == optionGroupId && !g.IsRemoved);
        group?.MarkAsRemoved();
    }

    public override void MarkAsRemoved()
    {
        base.MarkAsRemoved();
        foreach (var group in _optionGroups.Where(g => !g.IsRemoved))
        {
            group.MarkAsRemoved();
        }
    }

    public PriceCalculationResult CalculateFinalPrice(IEnumerable<Guid> selectedOptionIds)
    {
        ArgumentNullException.ThrowIfNull(selectedOptionIds);

        var distinctSelectedIds = selectedOptionIds.Distinct().ToHashSet();

        // Only active, non-removed groups and options are eligible for pricing;
        // any stale or inactive selection is rejected explicitly below.
        var activeGroups = _optionGroups
            .Where(g => !g.IsRemoved && g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name)
            .ToList();

        var activeOptionLookup = activeGroups
            .SelectMany(g => g.Options
                .Where(o => !o.IsRemoved && o.IsActive)
                .Select(o => (Group: g, Option: o)))
            .ToDictionary(x => x.Option.Id, x => x);

        var invalidOptionIds = distinctSelectedIds
            .Where(id => !activeOptionLookup.ContainsKey(id))
            .ToList();

        if (invalidOptionIds.Count > 0)
        {
            throw new DomainValidationException(
                $"One or more selected options do not belong to active option groups for product '{Title}'.");
        }

        var selectedByGroup = distinctSelectedIds
            .Select(id => activeOptionLookup[id])
            .GroupBy(x => x.Group.Id)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Option).ToList());

        foreach (var group in activeGroups)
        {
            selectedByGroup.TryGetValue(group.Id, out var chosen);
            var chosenCount = chosen?.Count ?? 0;

            if (group.IsRequired && chosenCount == 0)
            {
                throw new DomainValidationException(
                    $"Option group '{group.Name}' is required.");
            }

            if (group.SelectionType == OptionSelectionType.SingleSelect && chosenCount > 1)
            {
                throw new DomainValidationException(
                    $"Option group '{group.Name}' allows selecting only one option.");
            }
        }

        var appliedOptions = activeGroups
            .SelectMany(group => group.Options
                .Where(o => !o.IsRemoved && o.IsActive && distinctSelectedIds.Contains(o.Id))
                .OrderBy(o => o.DisplayOrder)
                .ThenBy(o => o.Name)
                .Select(option => new OptionPriceAdjustmentDetail(
                    group.Id,
                    group.Name,
                    option.Id,
                    option.Name,
                    option.PriceAdjustmentType,
                    option.PriceAdjustmentAmount,
                    option.CalculateDelta(BasePrice.Amount))))
            .ToList();

        var totalAdjustment = appliedOptions.Sum(x => x.ComputedDelta);
        // Clamp final price to zero so stacked discounts never produce a negative total.
        var finalPrice = Math.Max(
            0m,
            Math.Round(BasePrice.Amount + totalAdjustment, 2, MidpointRounding.AwayFromZero));

        return new PriceCalculationResult(
            Id,
            BasePrice.Amount,
            BasePrice.Currency,
            appliedOptions,
            totalAdjustment,
            finalPrice);
    }

    public IReadOnlyList<Guid> GetDefaultOptionIds()
    {
        var defaults = new List<Guid>();

        foreach (var group in _optionGroups
            .Where(g => !g.IsRemoved && g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name))
        {
            var activeOptions = group.Options
                .Where(o => !o.IsRemoved && o.IsActive)
                .OrderBy(o => o.DisplayOrder)
                .ThenBy(o => o.Name)
                .ToList();

            if (activeOptions.Count == 0)
            {
                continue;
            }

            var groupDefaults = activeOptions.Where(o => o.IsDefault).ToList();

            if (group.SelectionType == OptionSelectionType.SingleSelect)
            {
                var chosen = groupDefaults.FirstOrDefault() ?? (group.IsRequired ? activeOptions[0] : null);
                if (chosen is not null)
                {
                    defaults.Add(chosen.Id);
                }
            }
            else
            {
                if (groupDefaults.Count > 0)
                {
                    defaults.AddRange(groupDefaults.Select(o => o.Id));
                }
                else if (group.IsRequired)
                {
                    defaults.Add(activeOptions[0].Id);
                }
            }
        }

        return defaults;
    }

    public (decimal MinPrice, decimal MaxPrice) GetPriceRange()
    {
        decimal minDelta = 0m;
        decimal maxDelta = 0m;

        foreach (var group in _optionGroups.Where(g => !g.IsRemoved && g.IsActive))
        {
            var deltas = group.Options
                .Where(o => !o.IsRemoved && o.IsActive)
                .Select(o => o.CalculateDelta(BasePrice.Amount))
                .ToList();

            if (deltas.Count == 0)
            {
                continue;
            }

            // Optional groups allow picking nothing (0 delta), whereas required groups
            // force at least one option's delta into both the minimum and maximum bounds.
            if (group.SelectionType == OptionSelectionType.SingleSelect)
            {
                var groupMin = deltas.Min();
                var groupMax = deltas.Max();

                if (group.IsRequired)
                {
                    minDelta += groupMin;
                    maxDelta += groupMax;
                }
                else
                {
                    minDelta += Math.Min(0m, groupMin);
                    maxDelta += Math.Max(0m, groupMax);
                }
            }
            else
            {
                var negativeSum = deltas.Where(d => d < 0m).Sum();
                var positiveSum = deltas.Where(d => d > 0m).Sum();

                if (group.IsRequired)
                {
                    minDelta += negativeSum < 0m ? negativeSum : deltas.Min();
                    maxDelta += positiveSum > 0m ? positiveSum : deltas.Max();
                }
                else
                {
                    minDelta += negativeSum;
                    maxDelta += positiveSum;
                }
            }
        }

        var minPrice = Math.Max(0m, Math.Round(BasePrice.Amount + minDelta, 2, MidpointRounding.AwayFromZero));
        var maxPrice = Math.Max(0m, Math.Round(BasePrice.Amount + maxDelta, 2, MidpointRounding.AwayFromZero));
        return (minPrice, maxPrice);
    }

    private static (string Title, string Description) ValidateAndNormalize(
        string title,
        string description,
        Money basePrice,
        Guid categoryId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainValidationException("Product title is required.");
        }

        var trimmedTitle = title.Trim();
        if (trimmedTitle.Length > 200)
        {
            throw new DomainValidationException("Product title cannot exceed 200 characters.");
        }

        if (description is null)
        {
            throw new DomainValidationException("Product description is required.");
        }

        var trimmedDescription = description.Trim();
        if (trimmedDescription.Length > 4000)
        {
            throw new DomainValidationException("Product description cannot exceed 4000 characters.");
        }

        ArgumentNullException.ThrowIfNull(basePrice);
        if (basePrice.Amount < 0m)
        {
            throw new DomainValidationException("Product base price cannot be negative.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new DomainValidationException("Category is required.");
        }

        return (trimmedTitle, trimmedDescription);
    }
}
