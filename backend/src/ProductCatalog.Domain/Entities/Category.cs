using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Exceptions;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Domain.Entities;

public sealed class Category : BaseEntity
{
    private readonly List<Category> _subCategories = [];
    private readonly List<Product> _products = [];

    public string Name { get; private set; } = string.Empty;

    public Slug Slug { get; private set; } = null!;

    public string? Description { get; private set; }

    public int DisplayOrder { get; private set; }

    public Guid? ParentCategoryId { get; private set; }

    public Category? ParentCategory { get; private set; }

    public IReadOnlyCollection<Category> SubCategories => _subCategories.AsReadOnly();

    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

    private Category()
    {
    }

    private Category(
        string name,
        Slug slug,
        string? description,
        Guid? parentCategoryId,
        int displayOrder,
        bool isActive)
    {
        Name = name;
        Slug = slug;
        Description = description;
        ParentCategoryId = parentCategoryId;
        DisplayOrder = displayOrder;
        IsActive = isActive;
    }

    public static Category Create(
        string name,
        string? description,
        Guid? parentCategoryId,
        int displayOrder = 0,
        bool isActive = true)
    {
        var (normalizedName, normalizedDescription) = ValidateAndNormalize(name, description, displayOrder);
        var slug = Slug.Create(normalizedName);

        return new Category(
            normalizedName,
            slug,
            normalizedDescription,
            parentCategoryId,
            displayOrder,
            isActive);
    }

    public void Update(
        string name,
        string? description,
        Guid? parentCategoryId,
        int displayOrder,
        bool isActive)
    {
        if (parentCategoryId == Id)
        {
            throw new DomainValidationException("A category cannot be its own parent.");
        }

        var (normalizedName, normalizedDescription) = ValidateAndNormalize(name, description, displayOrder);

        Name = normalizedName;
        Slug = Slug.Create(normalizedName);
        Description = normalizedDescription;
        ParentCategoryId = parentCategoryId;
        DisplayOrder = displayOrder;
        IsActive = isActive;
    }

    private static (string Name, string? Description) ValidateAndNormalize(
        string name,
        string? description,
        int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("Category name is required.");
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > 150)
        {
            throw new DomainValidationException("Category name cannot exceed 150 characters.");
        }

        string? trimmedDescription = null;
        if (!string.IsNullOrWhiteSpace(description))
        {
            trimmedDescription = description.Trim();
            if (trimmedDescription.Length > 500)
            {
                throw new DomainValidationException("Category description cannot exceed 500 characters.");
            }
        }

        if (displayOrder < 0)
        {
            throw new DomainValidationException("Display order cannot be negative.");
        }

        return (trimmedName, trimmedDescription);
    }
}
