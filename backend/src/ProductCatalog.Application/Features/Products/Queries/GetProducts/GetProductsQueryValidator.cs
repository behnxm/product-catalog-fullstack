using FluentValidation;

namespace ProductCatalog.Application.Features.Products.Queries.GetProducts;

public sealed class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    private static readonly string[] AllowedSortValues =
    [
        "newest",
        "price_asc",
        "price_desc",
        "title_asc"
    ];

    public GetProductsQueryValidator()
    {
        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.MinPrice.HasValue)
            .WithMessage("Minimum price must be zero or greater.");

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.MaxPrice.HasValue)
            .WithMessage("Maximum price must be zero or greater.");

        RuleFor(x => x)
            .Must(x => !x.MinPrice.HasValue || !x.MaxPrice.HasValue || x.MaxPrice.Value >= x.MinPrice.Value)
            .WithMessage("Maximum price must be greater than or equal to minimum price.");

        RuleFor(x => x.SortBy)
            .Must(sort => string.IsNullOrWhiteSpace(sort) ||
                          AllowedSortValues.Contains(sort.Trim().ToLowerInvariant()))
            .WithMessage("SortBy must be one of: newest, price_asc, price_desc, title_asc.");
    }
}
