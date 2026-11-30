namespace SmartProcure.Domain.Common;

/// <summary>Every persisted object. Ids are generated in .NET so aggregates are complete before saving.</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = SequentialGuid.NewGuid();
}

/// <summary>Marks a row that belongs to exactly one tenant. Enforced by EF Core filters and SQL Server RLS.</summary>
public interface ITenantOwned
{
    Guid TenantId { get; }
}

/// <summary>
/// Base for tenant-owned rows. TenantId has no public setter: the persistence write guard stamps it
/// from the current tenant context on insert and rejects any change afterwards.
/// </summary>
public abstract class TenantEntity : Entity, ITenantOwned
{
    public Guid TenantId { get; private set; }
}

public interface IAuditable
{
    DateTime CreatedAt { get; }
    Guid? CreatedBy { get; }
    DateTime? ModifiedAt { get; }
    Guid? ModifiedBy { get; }
}

public abstract class AuditableTenantEntity : TenantEntity, IAuditable
{
    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTime? ModifiedAt { get; private set; }
    public Guid? ModifiedBy { get; private set; }
}

/// <summary>Consistency boundary. RowVersion protects the root and every child saved with it.</summary>
public abstract class AggregateRoot : AuditableTenantEntity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}

/// <summary>Master data that is hidden rather than removed, so documents that reference it stay valid.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTime? DeletedAt { get; }
    Guid? DeletedBy { get; }
}

public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}
