using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Infrastructure.Persistence;

public sealed class ProductCatalogDbContext(
    DbContextOptions<ProductCatalogDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductOptionGroup> ProductOptionGroups => Set<ProductOptionGroup>();

    public DbSet<ProductOption> ProductOptions => Set<ProductOption>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProductCatalogDbContext).Assembly);

        // Apply global soft-delete filters so removed records never leak into regular queries.
        modelBuilder.Entity<Category>().HasQueryFilter(e => !e.IsRemoved);
        modelBuilder.Entity<Product>().HasQueryFilter(e => !e.IsRemoved);
        modelBuilder.Entity<ProductOptionGroup>().HasQueryFilter(e => !e.IsRemoved);
        modelBuilder.Entity<ProductOption>().HasQueryFilter(e => !e.IsRemoved);
    }
}
