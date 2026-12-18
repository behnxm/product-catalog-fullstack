using Mediator;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Commands.ToggleCategoryStatus;

public sealed class ToggleCategoryStatusCommandHandler(
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ToggleCategoryStatusCommand>
{
    public async ValueTask<Unit> Handle(
        ToggleCategoryStatusCommand command,
        CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Category), command.Id);

        category.SetActiveStatus(command.IsActive);
        categoryRepository.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
