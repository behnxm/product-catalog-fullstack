using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Mappings;

public static class ProductMappings
{
    public static ProductListItemResponse ToListItemResponse(this Product product)
    {
        var (minPrice, maxPrice) = product.GetPriceRange();
        var activeGroupCount = product.OptionGroups.Count(g => !g.IsRemoved && g.IsActive);

        return new ProductListItemResponse(
            product.Id,
            product.Title,
            product.Slug.Value,
            product.Description,
            product.BasePrice.Amount,
            product.BasePrice.Currency,
            minPrice,
            maxPrice,
            product.CategoryId,
            product.Category?.Name ?? string.Empty,
            activeGroupCount,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc);
    }

    public static ProductDetailResponse ToDetailResponse(
        this Product product,
        IReadOnlyList<CategoryBreadcrumbResponse> breadcrumbs)
    {
        var (minPrice, maxPrice) = product.GetPriceRange();

        var groups = product.OptionGroups
            .Where(g => !g.IsRemoved)
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name)
            .Select(g => new ProductOptionGroupResponse(
                g.Id,
                g.Name,
                g.SelectionType,
                g.IsRequired,
                g.DisplayOrder,
                g.IsActive,
                g.Options
                    .Where(o => !o.IsRemoved)
                    .OrderBy(o => o.DisplayOrder)
                    .ThenBy(o => o.Name)
                    .Select(o => new ProductOptionResponse(
                        o.Id,
                        o.Name,
                        o.PriceAdjustmentType,
                        o.PriceAdjustmentAmount,
                        o.IsDefault,
                        o.DisplayOrder,
                        o.IsActive))
                    .ToList()))
            .ToList();

        var defaultOptionIds = product.GetDefaultOptionIds();
        var canCalculateDefaults = product.OptionGroups
            .Where(g => !g.IsRemoved && g.IsActive && g.IsRequired)
            .All(g => g.Options.Any(o => !o.IsRemoved && o.IsActive));

        var defaultPrice = canCalculateDefaults
            ? product.CalculateFinalPrice(defaultOptionIds).ToResponse()
            : new CalculateProductPriceResponse(
                product.Id,
                product.BasePrice.Amount,
                product.BasePrice.Currency,
                [],
                0m,
                product.BasePrice.Amount);

        return new ProductDetailResponse(
            product.Id,
            product.Title,
            product.Slug.Value,
            product.Description,
            product.BasePrice.Amount,
            product.BasePrice.Currency,
            minPrice,
            maxPrice,
            product.CategoryId,
            product.Category?.Name ?? string.Empty,
            breadcrumbs,
            groups,
            defaultOptionIds,
            defaultPrice,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc);
    }

    public static CalculateProductPriceResponse ToResponse(this PriceCalculationResult result) =>
        new(
            result.ProductId,
            result.BasePrice,
            result.Currency,
            result.AppliedOptions
                .Select(o => new AppliedOptionAdjustmentResponse(
                    o.GroupId,
                    o.GroupName,
                    o.OptionId,
                    o.OptionName,
                    o.AdjustmentType,
                    o.AdjustmentAmount,
                    o.ComputedDelta))
                .ToList(),
            result.TotalAdjustment,
            result.FinalPrice);
}
