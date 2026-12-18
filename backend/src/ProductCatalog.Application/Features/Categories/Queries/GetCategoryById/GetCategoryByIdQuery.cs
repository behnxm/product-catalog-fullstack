using Mediator;
using ProductCatalog.Application.Features.Categories.Models;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoryById;

public sealed record GetCategoryByIdQuery(Guid Id) : IQuery<CategoryResponse>;
