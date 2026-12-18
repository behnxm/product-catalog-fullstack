using Mediator;
using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoryTree;

public sealed class GetCategoryTreeQueryHandler(ICategoryRepository categoryRepository)
    : IQueryHandler<GetCategoryTreeQuery, IReadOnlyList<CategoryTreeNodeResponse>>
{
    public async ValueTask<IReadOnlyList<CategoryTreeNodeResponse>> Handle(
        GetCategoryTreeQuery query,
        CancellationToken cancellationToken)
    {
        var categories = await categoryRepository.GetAllAsync(
            query.IncludeInactive,
            cancellationToken);

        var childrenLookup = categories
            .Where(c => c.ParentCategoryId.HasValue)
            .GroupBy(c => c.ParentCategoryId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToList());

        var roots = categories
            .Where(c => !c.ParentCategoryId.HasValue)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToList();

        return roots
            .Select(root => BuildNode(root, childrenLookup, query.IncludeInactive))
            .ToList();
    }

    private static CategoryTreeNodeResponse BuildNode(
        Category category,
        IReadOnlyDictionary<Guid, List<Category>> childrenLookup,
        bool includeInactive)
    {
        var childNodes = childrenLookup.TryGetValue(category.Id, out var children)
            ? children.Select(c => BuildNode(c, childrenLookup, includeInactive)).ToList()
            : [];

        var directProductCount = category.Products.Count(p =>
            !p.IsRemoved && (includeInactive || p.IsActive));

        var totalProductCount = directProductCount + childNodes.Sum(c => c.TotalProductCount);

        return new CategoryTreeNodeResponse(
            category.Id,
            category.Name,
            category.Slug.Value,
            category.Description,
            category.DisplayOrder,
            category.ParentCategoryId,
            category.IsActive,
            directProductCount,
            totalProductCount,
            childNodes);
    }
}
