using Mediator;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository)
    : IQueryHandler<GetProductByIdQuery, ProductDetailResponse>
{
    public async ValueTask<ProductDetailResponse> Handle(
        GetProductByIdQuery query,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdWithOptionsAsync(
            query.Id,
            asTracking: false,
            cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), query.Id);

        var ancestors = await categoryRepository.GetAncestorChainAsync(
            product.CategoryId,
            cancellationToken);

        var breadcrumbs = ancestors.Select(c => c.ToBreadcrumb()).ToList();
        return product.ToDetailResponse(breadcrumbs);
    }
}
