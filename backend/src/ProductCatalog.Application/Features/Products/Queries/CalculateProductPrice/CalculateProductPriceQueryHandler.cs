using Mediator;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Queries.CalculateProductPrice;

public sealed class CalculateProductPriceQueryHandler(IProductRepository productRepository)
    : IQueryHandler<CalculateProductPriceQuery, CalculateProductPriceResponse>
{
    public async ValueTask<CalculateProductPriceResponse> Handle(
        CalculateProductPriceQuery query,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdWithOptionsAsync(
            query.ProductId,
            asTracking: false,
            cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), query.ProductId);

        var result = product.CalculateFinalPrice(query.SelectedOptionIds);
        return result.ToResponse();
    }
}
