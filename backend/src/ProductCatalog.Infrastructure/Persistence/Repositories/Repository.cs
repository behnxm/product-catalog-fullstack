using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Interfaces;

namespace ProductCatalog.Infrastructure.Persistence.Repositories;

public class Repository<T>(ProductCatalogDbContext dbContext) : IRepository<T>
    where T : BaseEntity
{
    protected ProductCatalogDbContext DbContext { get; } = dbContext;

    protected DbSet<T> DbSet { get; } = dbContext.Set<T>();

    public virtual Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        DbSet.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(e => e.Id == id, cancellationToken);

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await DbSet.AddAsync(entity, cancellationToken);

    public virtual void Update(T entity) => DbSet.Update(entity);

    public virtual void SoftDelete(T entity)
    {
        entity.MarkAsRemoved();
        DbSet.Update(entity);
    }
}
