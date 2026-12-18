using Mediator;
using ProductCatalog.Application.Features.Categories.Models;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoriesFlat;

public sealed record GetCategoriesFlatQuery(bool IncludeInactive = false)
    : IQuery<IReadOnlyList<CategoryResponse>>;
