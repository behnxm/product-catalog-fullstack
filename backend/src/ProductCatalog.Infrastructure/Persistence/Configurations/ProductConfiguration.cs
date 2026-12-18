using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);
        // Keys are generated client-side via Guid.CreateVersion7() in BaseEntity.
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Slug)
            .HasConversion(s => s.Value, v => Slug.Create(v))
            .HasMaxLength(200)
            .IsRequired();

        // Filtered unique index allows soft-deleted product slugs to be reused later.
        builder.HasIndex(p => p.Slug)
            .IsUnique()
            .HasFilter("[IsRemoved] = 0");

        builder.Property(p => p.Description)
            .HasMaxLength(4000)
            .IsRequired();

        builder.ComplexProperty(p => p.BasePrice, bp =>
        {
            bp.Property(m => m.Amount)
                .HasColumnName("BasePrice")
                .HasPrecision(18, 2)
                .IsRequired();

            bp.Property(m => m.Currency)
                .HasColumnName("Currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        builder.Property(p => p.IsActive)
            .IsRequired();

        builder.Property(p => p.IsRemoved)
            .IsRequired();

        builder.Property(p => p.CreatedAtUtc)
            .IsRequired();

        builder.Property(p => p.UpdatedAtUtc)
            .IsRequired();

        // Restrict physical deletes; soft deletion cascades through Product.MarkAsRemoved().
        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(p => p.OptionGroups)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.IsActive);
        builder.HasIndex(p => p.IsRemoved);
    }
}
