using Mediator;
using ProductCatalog.Application.Features.Categories.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Application.Features.Categories.Commands.UpdateCategory;

public sealed class UpdateCategoryCommandHandler(
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateCategoryCommand, CategoryResponse>
{
    public async ValueTask<CategoryResponse> Handle(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdWithDetailsAsync(command.Id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Category), command.Id);

        if (command.ParentCategoryId.HasValue)
        {
            if (command.ParentCategoryId.Value == command.Id)
            {
                throw new DomainValidationException("A category cannot be its own parent.");
            }

            var parentExists = await categoryRepository.ExistsAsync(
                command.ParentCategoryId.Value,
                cancellationToken);

            if (!parentExists)
            {
                throw new EntityNotFoundException(nameof(Category), command.ParentCategoryId.Value);
            }

            // Walk the subtree rooted at this category so moving it under any child or
            // grandchild is caught before creating a cycle in the adjacency list.
            var descendants = await categoryRepository.GetDescendantCategoryIdsAsync(
                command.Id,
                cancellationToken);

            if (descendants.Contains(command.ParentCategoryId.Value))
            {
                throw new DomainValidationException(
                    "Cannot move a category under one of its own subcategories.");
            }
        }

        category.Update(
            command.Name,
            command.Description,
            command.ParentCategoryId,
            command.DisplayOrder,
            command.IsActive);

        if (await categoryRepository.SlugExistsAsync(
            category.Slug.Value,
            excludeCategoryId: command.Id,
            cancellationToken: cancellationToken))
        {
            throw new ConflictException(
                $"A category with slug '{category.Slug.Value}' already exists.");
        }

        categoryRepository.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await categoryRepository.GetByIdWithDetailsAsync(category.Id, cancellationToken)
            ?? category;

        return updated.ToResponse();
    }
}
