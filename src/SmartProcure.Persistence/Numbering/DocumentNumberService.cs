using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Processes;

namespace SmartProcure.Persistence.Numbering;

/// <summary>
/// Spec 5.1. Works on a fresh AppDbContext in its own scope (same tenant), so the UPDATE … OUTPUT runs and commits on
/// its own and never joins the caller's transaction. The row lock is held only for that one statement.
/// For a yearly sequence the first number of a new year inserts that year's row; if two requests race to insert it,
/// the loser hits the unique key and simply retries the UPDATE.
/// </summary>
public sealed class DocumentNumberService(IServiceScopeFactory scopes, ITenantContext tenant) : IDocumentNumberService
{
    public async Task<string> NextAsync(string sequenceKey, Guid? branchId, DateOnly documentDate, CancellationToken ct = default)
    {
        var tenantId = tenant.RequiredTenantId;
        var key = sequenceKey.Trim().ToUpperInvariant();

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetTenant(tenantId, tenant.State ?? TenantState.Active);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // The newest row for this key (branch first, then organization-wide) gives the reset policy, prefix and pattern.
        var template = await LatestAsync(db, key, branchId, ct);
        if (template is null && branchId is not null)
        {
            branchId = null;
            template = await LatestAsync(db, key, null, ct);
        }
        if (template is null)
        {
            throw new DomainException("numbering.missing", $"No numbering sequence '{key}' is set up.");
        }

        var period = DocumentSequence.PeriodFor(template.ResetPolicy, documentDate);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var taken = await TakeAsync(db, tenantId, key, branchId, period, ct);
            if (taken is not null)
            {
                return DocumentSequence.FormatNumber(taken.Prefix, taken.Pattern, taken.Value, documentDate);
            }

            // First number of a new period: start that period's row, then take from it.
            db.DocumentSequences.Add(new DocumentSequence(key, branchId, template.Prefix, template.Pattern, template.ResetPolicy, period));
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                db.ChangeTracker.Clear(); // someone else created it first; take from theirs
            }
        }
        throw new InvalidOperationException($"Could not take a number from sequence '{key}'.");
    }

    private static Task<DocumentSequence?> LatestAsync(AppDbContext db, string key, Guid? branchId, CancellationToken ct) =>
        db.DocumentSequences.AsNoTracking()
            .Where(s => s.SequenceKey == key && s.BranchId == branchId)
            .OrderByDescending(s => s.CurrentPeriod)
            .FirstOrDefaultAsync(ct);

    private static async Task<TakenNumber?> TakeAsync(AppDbContext db, Guid tenantId, string key, Guid? branchId, int period, CancellationToken ct)
    {
        // Two shapes so the lookup is always a seek on UX_DocumentSequences_TenantId_Key_Branch_Period.
        var query = branchId is { } branch
            ? db.Database.SqlQuery<TakenNumber>($"""
                UPDATE [process].[DocumentSequences] WITH (UPDLOCK, ROWLOCK)
                SET [NextValue] = [NextValue] + 1
                OUTPUT deleted.[NextValue] AS [Value], deleted.[Prefix], deleted.[Pattern]
                WHERE [TenantId] = {tenantId} AND [SequenceKey] = {key} AND [BranchId] = {branch} AND [CurrentPeriod] = {period}
                """)
            : db.Database.SqlQuery<TakenNumber>($"""
                UPDATE [process].[DocumentSequences] WITH (UPDLOCK, ROWLOCK)
                SET [NextValue] = [NextValue] + 1
                OUTPUT deleted.[NextValue] AS [Value], deleted.[Prefix], deleted.[Pattern]
                WHERE [TenantId] = {tenantId} AND [SequenceKey] = {key} AND [BranchId] IS NULL AND [CurrentPeriod] = {period}
                """);
        return (await query.ToListAsync(ct)).SingleOrDefault();
    }

    internal sealed class TakenNumber
    {
        public long Value { get; set; }
        public string Prefix { get; set; } = "";
        public string Pattern { get; set; } = "";
    }
}
