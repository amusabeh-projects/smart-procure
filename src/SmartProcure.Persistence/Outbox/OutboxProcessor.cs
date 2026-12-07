using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Shared;

namespace SmartProcure.Persistence.Outbox;

/// <summary>
/// Runs as app_platform through PlatformDbContext (raw SQL, so the platform model stays unchanged).
/// A batch is claimed with UPDLOCK + READPAST, so parallel processors never take the same message;
/// claiming also pushes NextAttemptAt out by a lease, so a crashed processor's messages come back later.
/// Each message is handled in its own scope with its tenant set, as CLAUDE.md requires for background work.
/// </summary>
public sealed class OutboxProcessor(PlatformDbContext db, IServiceScopeFactory scopes, IClock clock) : IOutboxProcessor
{
    public const string JobName = "outbox";
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(2);

    public async Task<int> ProcessBatchAsync(int batchSize, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var lease = now + Lease;
        var claimed = await db.Database.SqlQuery<ClaimedMessage>($"""
            WITH due AS (
                SELECT TOP ({batchSize}) *
                FROM [common].[OutboxMessages] WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE [ProcessedAt] IS NULL AND [Attempts] < {OutboxMessage.MaxAttempts}
                  AND ([NextAttemptAt] IS NULL OR [NextAttemptAt] <= {now})
                ORDER BY [OccurredAt])
            UPDATE due SET [Attempts] = [Attempts] + 1, [NextAttemptAt] = {lease}
            OUTPUT inserted.[Id], inserted.[TenantId], inserted.[Type], inserted.[Payload], inserted.[Attempts]
            """).ToListAsync(ct);
        if (claimed.Count == 0)
        {
            return 0;
        }

        var run = new BackgroundJobRun(JobName, null, now);
        var failures = 0;
        string? lastError = null;
        foreach (var message in claimed.OrderBy(m => m.Attempts))
        {
            var error = await DeliverAsync(message, ct);
            if (error is null)
            {
                await db.Database.ExecuteSqlAsync($"""
                    UPDATE [common].[OutboxMessages] SET [ProcessedAt] = {clock.UtcNow}, [NextAttemptAt] = NULL, [Error] = NULL
                    WHERE [Id] = {message.Id}
                    """, ct);
            }
            else
            {
                failures++;
                lastError = error;
                var retryAt = clock.UtcNow + Backoff(message.Attempts);
                await db.Database.ExecuteSqlAsync($"""
                    UPDATE [common].[OutboxMessages] SET [Error] = {Truncate(error)}, [NextAttemptAt] = {retryAt}
                    WHERE [Id] = {message.Id}
                    """, ct);
            }
        }

        var status = failures == 0 ? JobRunStatus.Succeeded : JobRunStatus.Failed;
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO [common].[BackgroundJobRuns] ([Id], [TenantId], [JobName], [StartedAt], [FinishedAt], [Status], [ItemsProcessed], [Error])
            VALUES ({run.Id}, NULL, {JobName}, {now}, {clock.UtcNow}, {(byte)status}, {claimed.Count - failures},
                    {(lastError is null ? null : Truncate($"{failures} failed; last: {lastError}"))})
            """, ct);
        return claimed.Count;
    }

    /// <summary>Returns null when every matching handler succeeded, otherwise the error.</summary>
    private async Task<string?> DeliverAsync(ClaimedMessage message, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            if (message.TenantId is { } tenantId)
            {
                var tenant = await services.GetRequiredService<ITenantDirectory>().GetAsync(tenantId, ct);
                if (tenant is null)
                {
                    return $"Tenant {tenantId} was not found.";
                }
                services.GetRequiredService<ITenantContextSetter>().SetTenant(tenantId, tenant.State);
            }
            else
            {
                services.GetRequiredService<ITenantContextSetter>().SetPlatformScope();
            }

            var envelope = new OutboxEnvelope(message.Id, message.TenantId, message.Type, message.Payload, message.Attempts);
            foreach (var handler in services.GetServices<IOutboxHandler>().Where(h => h.CanHandle(message.Type)))
            {
                await handler.HandleAsync(envelope, ct);
            }
            return null; // no handler is fine: the event is recorded and nothing needs to react yet
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    /// <summary>30 s, 1 min, 2 min … capped at 1 hour.</summary>
    internal static TimeSpan Backoff(int attempts) =>
        TimeSpan.FromSeconds(Math.Min(3600, 30 * Math.Pow(2, Math.Max(0, attempts - 1))));

    private static string Truncate(string value) => value.Length <= 2000 ? value : value[..2000];

    internal sealed class ClaimedMessage
    {
        public Guid Id { get; set; }
        public Guid? TenantId { get; set; }
        public string Type { get; set; } = "";
        public string Payload { get; set; } = "";
        public int Attempts { get; set; }
    }
}
