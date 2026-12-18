using Mediator;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Commands.DeleteProduct;

public sealed class DeleteProductCommandHandler(
    IProductRepository productRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteProductCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteProductCommand command,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdWithOptionsAsync(
            command.Id,
            asTracking: true,
            cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), command.Id);

        productRepository.SoftDelete(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
