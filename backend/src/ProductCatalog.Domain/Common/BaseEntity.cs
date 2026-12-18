namespace ProductCatalog.Domain.Common;

public abstract class BaseEntity
{
    // Time-ordered UUID v7 keys preserve clustered index locality in SQL Server
    // while still letting us assign IDs client-side before SaveChangesAsync.
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    public bool IsRemoved { get; protected set; }

    public bool IsActive { get; protected set; } = true;

    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; protected set; }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void SetActiveStatus(bool isActive) => IsActive = isActive;

    public virtual void MarkAsRemoved()
    {
        IsRemoved = true;
        IsActive = false;
    }

    public void SetCreatedAtUtc(DateTime utcNow) => CreatedAtUtc = utcNow;

    public void SetUpdatedAtUtc(DateTime utcNow) => UpdatedAtUtc = utcNow;
}
