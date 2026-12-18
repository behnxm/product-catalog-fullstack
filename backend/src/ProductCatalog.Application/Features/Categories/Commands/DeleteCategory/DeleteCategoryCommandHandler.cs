using Mediator;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Commands.DeleteCategory;

public sealed class DeleteCategoryCommandHandler(
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteCategoryCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Category), command.Id);

        if (await categoryRepository.HasActiveChildrenAsync(command.Id, cancellationToken))
        {
            throw new ConflictException(
                "Cannot delete a category that still has subcategories.");
        }

        if (await categoryRepository.HasActiveProductsAsync(command.Id, cancellationToken))
        {
            throw new ConflictException(
                "Cannot delete a category that still contains products.");
        }

        categoryRepository.SoftDelete(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
