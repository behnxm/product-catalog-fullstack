using Mediator;
using ProductCatalog.Application.Features.Categories.Models;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoryTree;

public sealed record GetCategoryTreeQuery(bool IncludeInactive = false)
    : IQuery<IReadOnlyList<CategoryTreeNodeResponse>>;
