using Mediator;
using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Queries.GetCategoryById;

public sealed class GetCategoryByIdQueryHandler(ICategoryRepository categoryRepository)
    : IQueryHandler<GetCategoryByIdQuery, CategoryResponse>
{
    public async ValueTask<CategoryResponse> Handle(
        GetCategoryByIdQuery query,
        CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdWithDetailsAsync(query.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Category), query.Id);

        return category.ToResponse();
    }
}
