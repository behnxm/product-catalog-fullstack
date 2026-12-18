using Mediator;
using ProductCatalog.Application.Features.Products.Models;

namespace ProductCatalog.Application.Features.Products.Queries.CalculateProductPrice;

public sealed record CalculateProductPriceQuery(
    Guid ProductId,
    IReadOnlyList<Guid> SelectedOptionIds) : IQuery<CalculateProductPriceResponse>;
