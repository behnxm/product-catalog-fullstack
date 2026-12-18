using Mediator;
using ProductCatalog.Application.Features.Categories.Models;

namespace ProductCatalog.Application.Features.Categories.Commands.CreateCategory;

public sealed record CreateCategoryCommand(
    string Name,
    string? Description,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive) : ICommand<CategoryResponse>;
