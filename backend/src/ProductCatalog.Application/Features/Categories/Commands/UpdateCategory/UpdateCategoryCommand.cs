using Mediator;
using ProductCatalog.Application.Features.Categories.Models;

namespace ProductCatalog.Application.Features.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(
    Guid Id,
    string Name,
    string? Description,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive) : ICommand<CategoryResponse>;
