using Mediator;
using ProductCatalog.Application.Features.Products.Models;
using ProductCatalog.Application.Mappings;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.Interfaces;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Application.Features.Products.Commands.CreateProduct;

public sealed class CreateProductCommandHandler(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateProductCommand, ProductDetailResponse>
{
    public async ValueTask<ProductDetailResponse> Handle(
        CreateProductCommand command,
        CancellationToken cancellationToken)
    {
        var categoryExists = await categoryRepository.ExistsAsync(command.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            throw new EntityNotFoundException(nameof(Category), command.CategoryId);
        }

        var money = Money.NonNegative(command.BasePrice, command.Currency);
        var product = Product.Create(
            command.Title,
            command.Description,
            money,
            command.CategoryId,
            command.IsActive);

        if (await productRepository.SlugExistsAsync(product.Slug.Value, cancellationToken: cancellationToken))
        {
            throw new ConflictException(
                $"A product with slug '{product.Slug.Value}' already exists.");
        }

        foreach (var groupInput in command.OptionGroups)
        {
            var group = product.AddOptionGroup(
                groupInput.Name,
                groupInput.SelectionType,
                groupInput.IsRequired,
                groupInput.DisplayOrder,
                groupInput.IsActive);

            foreach (var optionInput in groupInput.Options)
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

        await productRepository.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await productRepository.GetByIdWithOptionsAsync(
            product.Id,
            asTracking: false,
            cancellationToken) ?? product;

        var ancestors = await categoryRepository.GetAncestorChainAsync(
            created.CategoryId,
            cancellationToken);

        return created.ToDetailResponse(ancestors.Select(c => c.ToBreadcrumb()).ToList());
    }
}
