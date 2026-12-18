using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductOptionConfiguration : IEntityTypeConfiguration<ProductOption>
{
    public void Configure(EntityTypeBuilder<ProductOption> builder)
    {
        builder.ToTable("ProductOptions");

        builder.HasKey(o => o.Id);
        // Keys are generated client-side via Guid.CreateVersion7() in BaseEntity.
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(o => o.PriceAdjustmentType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(o => o.PriceAdjustmentAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.IsDefault)
            .IsRequired();

        builder.Property(o => o.DisplayOrder)
            .IsRequired();

        builder.Property(o => o.IsActive)
            .IsRequired();

        builder.Property(o => o.IsRemoved)
            .IsRequired();

        builder.Property(o => o.CreatedAtUtc)
            .IsRequired();

        builder.Property(o => o.UpdatedAtUtc)
            .IsRequired();

        // Restrict physical deletes; soft deletion cascades from the parent option group.
        builder.HasOne(o => o.OptionGroup)
            .WithMany(g => g.Options)
            .HasForeignKey(o => o.ProductOptionGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => o.ProductOptionGroupId);
        builder.HasIndex(o => o.IsActive);
        builder.HasIndex(o => o.IsRemoved);
    }
}
