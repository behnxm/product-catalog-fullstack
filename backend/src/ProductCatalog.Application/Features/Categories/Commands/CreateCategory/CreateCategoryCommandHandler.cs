using Mediator;
using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Commands.CreateCategory;

public sealed class CreateCategoryCommandHandler(
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCategoryCommand, CategoryResponse>
{
    public async ValueTask<CategoryResponse> Handle(
        CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        if (command.ParentCategoryId.HasValue)
        {
            var parentExists = await categoryRepository.ExistsAsync(
                command.ParentCategoryId.Value,
                cancellationToken);

            if (!parentExists)
            {
                throw new EntityNotFoundException(nameof(Category), command.ParentCategoryId.Value);
            }
        }

        var category = Category.Create(
            command.Name,
            command.Description,
            command.ParentCategoryId,
            command.DisplayOrder,
            command.IsActive);

        if (await categoryRepository.SlugExistsAsync(category.Slug.Value, cancellationToken: cancellationToken))
        {
            throw new ConflictException(
                $"A category with slug '{category.Slug.Value}' already exists.");
        }

        await categoryRepository.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await categoryRepository.GetByIdWithDetailsAsync(category.Id, cancellationToken)
            ?? category;

        return created.ToResponse();
    }
}
