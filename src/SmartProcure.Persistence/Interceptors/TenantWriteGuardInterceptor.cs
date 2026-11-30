using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;

namespace SmartProcure.Persistence.Interceptors;

/// <summary>
/// Layer 3 of tenant isolation (writes). Stamps TenantId on inserts and throws if any tracked
/// tenant-owned row belongs to, or is being moved to, another tenant.
/// </summary>
public sealed class TenantWriteGuardInterceptor(ITenantContext tenant) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Guard(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Guard(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Guard(DbContext? context)
    {
        if (context is null) return;

        var entries = context.ChangeTracker.Entries<ITenantOwned>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
        if (entries.Count == 0) return;

        var tenantId = tenant.RequiredTenantId;

        foreach (var entry in entries)
        {
            var property = entry.Property<Guid>(nameof(ITenantOwned.TenantId));
            switch (entry.State)
            {
                case EntityState.Added when property.CurrentValue == Guid.Empty:
                    property.CurrentValue = tenantId;
                    break;

                case EntityState.Added when property.CurrentValue != tenantId:
                    throw new TenantViolationException(entry.Metadata.ClrType.Name);

                case EntityState.Modified or EntityState.Deleted
                    // Compare values, not IsModified: a soft delete marks every property modified.
                    when property.OriginalValue != tenantId || property.CurrentValue != tenantId:
                    throw new TenantViolationException(entry.Metadata.ClrType.Name);
            }
        }
    }
}
