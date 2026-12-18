using FluentValidation;

namespace ProductCatalog.Application.Features.Products.Queries.CalculateProductPrice;

public sealed class CalculateProductPriceQueryValidator : AbstractValidator<CalculateProductPriceQuery>
{
    public CalculateProductPriceQueryValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("Product ID is required.");

        RuleFor(x => x.SelectedOptionIds)
            .NotNull().WithMessage("Selected option IDs collection is required.");
    }
}
