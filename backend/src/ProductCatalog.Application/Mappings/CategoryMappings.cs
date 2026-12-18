using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Mappings;

public static class CategoryMappings
{
    public static CategoryResponse ToResponse(this Category category, int? productCountOverride = null) =>
        new(
            category.Id,
            category.Name,
            category.Slug.Value,
            category.Description,
            category.DisplayOrder,
            category.ParentCategoryId,
            category.ParentCategory?.Name,
            category.IsActive,
            productCountOverride ?? category.Products.Count(p => !p.IsRemoved),
            category.CreatedAtUtc,
            category.UpdatedAtUtc);

    public static CategoryBreadcrumbResponse ToBreadcrumb(this Category category) =>
        new(category.Id, category.Name, category.Slug.Value);
}
