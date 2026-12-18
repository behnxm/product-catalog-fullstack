using Mediator;
using ProductCatalog.Application.Features.Products.Models;

namespace ProductCatalog.Application.Features.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(Guid Id) : IQuery<ProductDetailResponse>;
