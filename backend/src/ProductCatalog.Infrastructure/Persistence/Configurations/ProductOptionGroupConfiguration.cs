using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductOptionGroupConfiguration : IEntityTypeConfiguration<ProductOptionGroup>
{
    public void Configure(EntityTypeBuilder<ProductOptionGroup> builder)
    {
        builder.ToTable("ProductOptionGroups");

        builder.HasKey(g => g.Id);
        // Keys are generated client-side via Guid.CreateVersion7() in BaseEntity.
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.Property(g => g.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(g => g.SelectionType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(g => g.IsRequired)
            .IsRequired();

        builder.Property(g => g.DisplayOrder)
            .IsRequired();

        builder.Property(g => g.IsActive)
            .IsRequired();

        builder.Property(g => g.IsRemoved)
            .IsRequired();

        builder.Property(g => g.CreatedAtUtc)
            .IsRequired();

        builder.Property(g => g.UpdatedAtUtc)
            .IsRequired();

        // Restrict physical deletes; soft deletion cascades from the parent Product.
        builder.HasOne(g => g.Product)
            .WithMany(p => p.OptionGroups)
            .HasForeignKey(g => g.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(g => g.Options)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(g => g.ProductId);
        builder.HasIndex(g => g.IsActive);
        builder.HasIndex(g => g.IsRemoved);
    }
}
