namespace ProductCatalog.Application.Features.Categories.Models;

public sealed record CategoryBreadcrumbResponse(
    Guid Id,
    string Name,
    string Slug);
