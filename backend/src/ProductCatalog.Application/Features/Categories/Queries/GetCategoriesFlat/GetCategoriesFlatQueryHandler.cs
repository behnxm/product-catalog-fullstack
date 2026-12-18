using Mediator;
using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoriesFlat;

public sealed class GetCategoriesFlatQueryHandler(ICategoryRepository categoryRepository)
    : IQueryHandler<GetCategoriesFlatQuery, IReadOnlyList<CategoryResponse>>
{
    public async ValueTask<IReadOnlyList<CategoryResponse>> Handle(
        GetCategoriesFlatQuery query,
        CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.GetAllAsync(
            query.IncludeInactive,
            cancellationToken);

        return categories
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => c.ToResponse(c.Products.Count(p => !p.IsRemoved && (query.IncludeInactive || p.IsActive))))
            .ToList();
    }
}
