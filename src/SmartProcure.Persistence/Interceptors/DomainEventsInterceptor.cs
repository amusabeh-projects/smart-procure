using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Shared;

namespace SmartProcure.Persistence.Interceptors;

/// <summary>
/// Turns the domain events raised by aggregates into a BusinessEvents row (activity timeline) and an
/// OutboxMessages row (delivered later by the outbox processor). Both are added to the same
/// SaveChanges, so the change and its events commit or fail together.
/// Runs after the audit stamps and before the AuditInterceptor and the tenant write guard.
/// </summary>
public sealed class DomainEventsInterceptor(ITenantContext tenant, ICurrentUser currentUser) : SaveChangesInterceptor
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Collect(DbContext? context)
    {
        if (context is null) return;

        var roots = context.ChangeTracker.Entries<AggregateRoot>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();
        if (roots.Count == 0) return;

        var tenantId = tenant.RequiredTenantId;
        var actor = currentUser.MembershipId;

        foreach (var root in roots)
        {
            foreach (var domainEvent in root.DomainEvents)
            {
                if (domainEvent is not BusinessEventOccurred e)
                {
                    continue; // other in-process event kinds get their own handling when they are introduced
                }
                var data = e.Data is { Count: > 0 } ? JsonSerializer.Serialize(e.Data, Json) : null;
                context.Add(new BusinessEvent(e.EventType, e.SubjectType, e.SubjectId, actor, data, e.OccurredAt));

                var payload = JsonSerializer.Serialize(new
                {
                    e.EventType,
                    e.SubjectType,
                    e.SubjectId,
                    ActorUserId = actor,
                    e.OccurredAt,
                    Data = e.Data,
                }, Json);
                context.Add(new OutboxMessage(tenantId, e.EventType, payload, e.OccurredAt));
            }
            root.ClearDomainEvents();
        }
    }
}
