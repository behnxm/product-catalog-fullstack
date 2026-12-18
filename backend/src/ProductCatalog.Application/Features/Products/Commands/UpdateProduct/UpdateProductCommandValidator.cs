using FluentValidation;

namespace ProductCatalog.Application.Features.Products.Commands.UpdateProduct;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Product ID is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Product title is required.")
            .MaximumLength(200).WithMessage("Product title cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Product description is required.")
            .MaximumLength(4000).WithMessage("Product description cannot exceed 4000 characters.");

        RuleFor(x => x.BasePrice)
            .GreaterThanOrEqualTo(0m).WithMessage("Base price must be zero or greater.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(3).WithMessage("Currency must be a 3-letter ISO code.")
            .Must(c => c.All(char.IsAsciiLetter)).WithMessage("Currency must contain only letters.");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Category is required.");

        RuleFor(x => x.OptionGroups)
            .Must(ProductOptionGroupInputValidator.HaveUniqueGroupNames)
            .WithMessage("Option group names within a product must be unique.");

        RuleForEach(x => x.OptionGroups)
            .SetValidator(new ProductOptionGroupInputValidator());
    }
}
