using Mediator;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.Products.Commands.UpdateProduct;

public sealed class UpdateProductCommandHandler(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateProductCommand, ProductDetailResponse>
{
    public async ValueTask<ProductDetailResponse> Handle(
        UpdateProductCommand command,
        CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdWithOptionsAsync(
            command.Id,
            asTracking: true,
            cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Product), command.Id);

        var categoryExists = await categoryRepository.ExistsAsync(command.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            throw new EntityNotFoundException(nameof(Category), command.CategoryId);
        }

        var money = Money.NonNegative(command.BasePrice, command.Currency);
        product.UpdateDetails(
            command.Title,
            command.Description,
            money,
            command.CategoryId,
            command.IsActive);

        if (await productRepository.SlugExistsAsync(
            product.Slug.Value,
            excludeProductId: command.Id,
            cancellationToken: cancellationToken))
        {
            throw new ConflictException(
                $"A product with slug '{product.Slug.Value}' already exists.");
        }

        ReconcileOptionGroups(product, command.OptionGroups);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await productRepository.GetByIdWithOptionsAsync(
            product.Id,
            asTracking: false,
            cancellationToken) ?? product;

        var ancestors = await categoryRepository.GetAncestorChainAsync(
            updated.CategoryId,
            cancellationToken);

        return updated.ToDetailResponse(ancestors.Select(c => c.ToBreadcrumb()).ToList());
    }

    // Reconcile option groups in place (soft-remove missing, update existing, add new)
    // so retained groups and options keep their stable primary keys across edits.
    private static void ReconcileOptionGroups(
        Product product,
        IReadOnlyList<ProductOptionGroupInput> incomingGroups)
    {
        var incomingGroupIds = incomingGroups
            .Where(g => g.Id.HasValue && g.Id.Value != Guid.Empty)
            .Select(g => g.Id!.Value)
            .ToHashSet();

        var groupsToRemove = product.OptionGroups
            .Where(g => !g.IsRemoved && !incomingGroupIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToList();

        foreach (var groupId in groupsToRemove)
        {
            product.RemoveOptionGroup(groupId);
        }

        foreach (var groupInput in incomingGroups)
        {
            if (groupInput.Id.HasValue && groupInput.Id.Value != Guid.Empty)
            {
                var existingGroup = product.OptionGroups
                    .FirstOrDefault(g => !g.IsRemoved && g.Id == groupInput.Id.Value)
                    ?? throw new EntityNotFoundException(nameof(ProductOptionGroup), groupInput.Id.Value);

                existingGroup.Update(
                    groupInput.Name,
                    groupInput.SelectionType,
                    groupInput.IsRequired,
                    groupInput.DisplayOrder,
                    groupInput.IsActive);

                ReconcileOptions(existingGroup, groupInput.Options);
            }
            else
            {
                var newGroup = product.AddOptionGroup(
                    groupInput.Name,
                    groupInput.SelectionType,
                    groupInput.IsRequired,
                    groupInput.DisplayOrder,
                    groupInput.IsActive);

                foreach (var optionInput in groupInput.Options)
                {
                    newGroup.AddOption(
                        optionInput.Name,
                        optionInput.PriceAdjustmentType,
                        optionInput.PriceAdjustmentAmount,
                        optionInput.IsDefault,
                        optionInput.DisplayOrder,
                        optionInput.IsActive);
                }
            }
        }
    }

    // Mirror the same diff-and-reconcile strategy for options inside each group.
    private static void ReconcileOptions(
        ProductOptionGroup group,
        IReadOnlyList<ProductOptionInput> incomingOptions)
    {
        var incomingOptionIds = incomingOptions
            .Where(o => o.Id.HasValue && o.Id.Value != Guid.Empty)
            .Select(o => o.Id!.Value)
            .ToHashSet();

        var optionsToRemove = group.Options
            .Where(o => !o.IsRemoved && !incomingOptionIds.Contains(o.Id))
            .Select(o => o.Id)
            .ToList();

        foreach (var optionId in optionsToRemove)
        {
            group.RemoveOption(optionId);
        }

        foreach (var optionInput in incomingOptions)
        {
            if (optionInput.Id.HasValue && optionInput.Id.Value != Guid.Empty)
            {
                group.UpdateOption(
                    optionInput.Id.Value,
                    optionInput.Name,
                    optionInput.PriceAdjustmentType,
                    optionInput.PriceAdjustmentAmount,
                    optionInput.IsDefault,
                    optionInput.DisplayOrder,
                    optionInput.IsActive);
            }
            else
            {
                group.AddOption(
                    optionInput.Name,
                    optionInput.PriceAdjustmentType,
                    optionInput.PriceAdjustmentAmount,
                    optionInput.IsDefault,
                    optionInput.DisplayOrder,
                    optionInput.IsActive);
            }
        }
    }
}
