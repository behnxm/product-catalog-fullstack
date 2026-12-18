using FluentValidation;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Domain.Enums;

namespace ProductCatalog.Application.Features.Products.Commands;

internal sealed class ProductOptionInputValidator : AbstractValidator<ProductOptionInput>
{
    public ProductOptionInputValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Option name is required.")
            .MaximumLength(150).WithMessage("Option name cannot exceed 150 characters.");

        RuleFor(x => x.PriceAdjustmentType)
            .IsInEnum().WithMessage("Invalid price adjustment type.");

        RuleFor(x => x.PriceAdjustmentAmount)
            .GreaterThanOrEqualTo(-100m)
            .When(x => x.PriceAdjustmentType == PriceAdjustmentType.Percentage)
            .WithMessage("Percentage adjustment cannot be less than -100%.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Option display order must be zero or greater.");
    }
}

internal sealed class ProductOptionGroupInputValidator : AbstractValidator<ProductOptionGroupInput>
{
    public ProductOptionGroupInputValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Option group name is required.")
            .MaximumLength(150).WithMessage("Option group name cannot exceed 150 characters.");

        RuleFor(x => x.SelectionType)
            .IsInEnum().WithMessage("Invalid option selection type.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Option group display order must be zero or greater.");

        RuleFor(x => x.Options)
            .NotEmpty().WithMessage("Each option group must contain at least one option.")
            .Must(HaveUniqueOptionNames).WithMessage("Option names within a group must be unique.");

        RuleFor(x => x)
            .Must(HaveAtMostOneActiveDefaultForSingleSelect)
            .WithMessage("A single-select option group can have at most one active default option.");

        RuleForEach(x => x.Options)
            .SetValidator(new ProductOptionInputValidator());
    }

    internal static bool HaveUniqueGroupNames(IReadOnlyList<ProductOptionGroupInput>? groups)
    {
        if (groups is null || groups.Count == 0)
        {
            return true;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups)
        {
            var normalized = group.Name?.Trim() ?? string.Empty;
            if (!seen.Add(normalized))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HaveUniqueOptionNames(IReadOnlyList<ProductOptionInput>? options)
    {
        if (options is null || options.Count == 0)
        {
            return true;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var option in options)
        {
            var normalized = option.Name?.Trim() ?? string.Empty;
            if (!seen.Add(normalized))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HaveAtMostOneActiveDefaultForSingleSelect(ProductOptionGroupInput group)
    {
        if (group.SelectionType != OptionSelectionType.SingleSelect || group.Options is null)
        {
            return true;
        }

        return group.Options.Count(o => o.IsActive && o.IsDefault) <= 1;
    }
}
