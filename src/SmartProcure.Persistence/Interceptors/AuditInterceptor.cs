using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Shared;

namespace SmartProcure.Persistence.Interceptors;

/// <summary>
/// Writes one AuditLogs row per inserted, changed or deleted tenant row, with only the changed fields
/// as { "Field": { "old": …, "new": … } } (spec section 6). It runs inside SaveChanges, so an audited
/// change can never be saved without its audit row. Values are recorded as they are stored
/// (enums as numbers, translated names as their JSON).
/// Skipped: entities marked [NotAudited] (the history tables themselves), properties marked
/// [AuditIgnore], keys, TenantId, row versions, the Created/Modified/Deleted stamps and computed columns.
/// </summary>
public sealed class AuditInterceptor(ICurrentUser currentUser, IClock clock) : SaveChangesInterceptor
{
    private static readonly HashSet<string> SkippedProperties =
    [
        nameof(Entity.Id), nameof(ITenantOwned.TenantId), nameof(AggregateRoot.RowVersion),
        nameof(IAuditable.CreatedAt), nameof(IAuditable.CreatedBy), nameof(IAuditable.ModifiedAt), nameof(IAuditable.ModifiedBy),
        nameof(ISoftDeletable.DeletedAt), nameof(ISoftDeletable.DeletedBy),
    ];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Write(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Write(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Write(DbContext? context)
    {
        if (context is null) return;

        var entries = context.ChangeTracker.Entries<ITenantOwned>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => !e.Metadata.ClrType.IsDefined(typeof(NotAuditedAttribute), inherit: false))
            .ToList();
        if (entries.Count == 0) return;

        var now = clock.UtcNow;
        var userId = currentUser.MembershipId;
        var correlationId = Activity.Current?.TraceId.ToHexString() ?? Guid.NewGuid().ToString("N");

        foreach (var entry in entries)
        {
            var (action, changes) = Describe(entry);
            if (changes.Count == 0 && action == AuditAction.Update)
            {
                continue; // touched but nothing really changed
            }
            context.Add(new AuditLog(entry.Metadata.ClrType.Name, entry.Property<Guid>(nameof(Entity.Id)).CurrentValue, action,
                JsonSerializer.Serialize(changes, DomainEventsInterceptor.Json), userId, null, correlationId, now));
        }
    }

    private static (AuditAction Action, Dictionary<string, object> Changes) Describe(EntityEntry entry)
    {
        var changes = new Dictionary<string, object>();
        var properties = entry.Properties.Where(p => IsAudited(p.Metadata));

        switch (entry.State)
        {
            case EntityState.Added:
                foreach (var p in properties)
                {
                    var value = ToStore(p.Metadata, p.CurrentValue);
                    if (value is not null) changes[p.Metadata.Name] = new { @new = value };
                }
                return (AuditAction.Create, changes);

            case EntityState.Deleted:
                foreach (var p in properties)
                {
                    var value = ToStore(p.Metadata, p.OriginalValue);
                    if (value is not null) changes[p.Metadata.Name] = new { old = value };
                }
                return (AuditAction.Delete, changes);

            default:
                foreach (var p in properties.Where(p => p.IsModified))
                {
                    var comparer = p.Metadata.GetValueComparer();
                    if (!comparer.Equals(p.OriginalValue, p.CurrentValue))
                    {
                        changes[p.Metadata.Name] = new { old = ToStore(p.Metadata, p.OriginalValue), @new = ToStore(p.Metadata, p.CurrentValue) };
                    }
                }
                var softDeleted = entry.Entity is ISoftDeletable
                    && entry.Property(nameof(ISoftDeletable.IsDeleted)) is { OriginalValue: false, CurrentValue: true };
                return (softDeleted ? AuditAction.SoftDelete : AuditAction.Update, changes);
        }
    }

    private static bool IsAudited(IProperty property) =>
        !SkippedProperties.Contains(property.Name)
        && !property.IsConcurrencyToken
        && property.GetComputedColumnSql() is null
        && property.PropertyInfo?.IsDefined(typeof(AuditIgnoreAttribute), inherit: true) != true;

    /// <summary>The value as the database stores it, so the JSON matches what a query would show.</summary>
    private static object? ToStore(IProperty property, object? value)
    {
        if (value is null) return null;
        var converter = property.GetValueConverter() ?? property.GetTypeMapping().Converter;
        return converter is null ? value : converter.ConvertToProvider(value);
    }
}
