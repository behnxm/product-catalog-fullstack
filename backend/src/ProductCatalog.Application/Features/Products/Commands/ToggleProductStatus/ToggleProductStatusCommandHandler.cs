using Mediator;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Products.Commands.ToggleProductStatus;

public sealed class ToggleProductStatusCommandHandler(
    IProductRepository productRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ToggleProductStatusCommand>
{
    public async ValueTask<Unit> Handle(
        ToggleProductStatusCommand command,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), command.Id);

        product.SetActiveStatus(command.IsActive);
        productRepository.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
