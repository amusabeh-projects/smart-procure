using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Procurement;

namespace SmartProcure.Persistence.Inventory;

/// <summary>
/// Implements spec 5.3. The whole posting runs inside the context's execution strategy, so a deadlock
/// or transient failure replays it from a clean change tracker; that is why callers must not leave
/// pending changes on the context.
/// </summary>
public sealed class InventoryPostingService(AppDbContext db, ITenantContext tenant, ICurrentUser user, IClock clock)
    : IInventoryPostingService
{
    public const string AllowNegativeStockSetting = "inventory.allowNegativeStock";

    public Task<PostingResult> PostAsync(IReadOnlyList<StockMovement> movements, CancellationToken ct = default)
    {
        if (movements.Count == 0)
        {
            return Task.FromResult(new PostingResult(0, 0));
        }
        return RunAsync(_ => Task.FromResult(movements), ct);
    }

    public Task<PostingResult> PostGoodsReceiptAsync(Guid goodsReceiptId, string number, CancellationToken ct = default) =>
        RunAsync(token => PrepareGoodsReceiptAsync(goodsReceiptId, number, token), ct);

    private async Task<PostingResult> RunAsync(Func<CancellationToken, Task<IReadOnlyList<StockMovement>>> prepare, CancellationToken ct)
    {
        if (db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException("Save or discard pending changes before posting stock; the posting saves only its own work.");
        }
        var tenantId = tenant.RequiredTenantId;

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            db.ChangeTracker.Clear(); // a replay must not see the previous attempt's in-memory changes
            await using var tx = await db.Database.BeginTransactionAsync(token);

            var movements = await prepare(token);
            var result = await ApplyAsync(tenantId, movements, token);

            await db.SaveChangesAsync(token);
            await tx.CommitAsync(token);
            db.ChangeTracker.Clear();
            return result;
        }, ct);
    }

    private async Task<PostingResult> ApplyAsync(Guid tenantId, IReadOnlyList<StockMovement> movements, CancellationToken ct)
    {
        if (movements.Count == 0)
        {
            return new PostingResult(0, 0);
        }

        // 1. Lock every affected balance row in one fixed order, so two postings can never wait on each other in a cycle.
        //    UPDLOCK + HOLDLOCK also locks the empty key range, so a missing balance row cannot be created twice.
        var keys = movements.Select(m => (m.ProductId, m.WarehouseId, m.LocationId)).Distinct()
            .OrderBy(k => k.ProductId).ThenBy(k => k.WarehouseId).ThenBy(k => k.LocationId ?? Guid.Empty).ToList();
        var lockedIds = new List<Guid>();
        foreach (var (productId, warehouseId, locationId) in keys)
        {
            // Two shapes so the lookup is always an index seek on the unique key (an OR on NULL could scan and lock more).
            var query = locationId is { } location
                ? db.Database.SqlQuery<Guid>($"""
                    SELECT [Id] AS [Value] FROM [inventory].[InventoryBalances] WITH (UPDLOCK, HOLDLOCK, ROWLOCK)
                    WHERE [TenantId] = {tenantId} AND [ProductId] = {productId} AND [WarehouseId] = {warehouseId}
                      AND [LocationId] = {location} AND [LotId] IS NULL
                    """)
                : db.Database.SqlQuery<Guid>($"""
                    SELECT [Id] AS [Value] FROM [inventory].[InventoryBalances] WITH (UPDLOCK, HOLDLOCK, ROWLOCK)
                    WHERE [TenantId] = {tenantId} AND [ProductId] = {productId} AND [WarehouseId] = {warehouseId}
                      AND [LocationId] IS NULL AND [LotId] IS NULL
                    """);
            lockedIds.AddRange(await query.ToListAsync(ct));
        }

        // 2. Idempotency, checked under the locks: skip movements whose source line and type were already posted.
        var lineIds = movements.Select(m => m.SourceLineId).Distinct().ToList();
        var existing = (await db.InventoryTransactions.AsNoTracking()
                .Where(t => lineIds.Contains(t.SourceLineId))
                .Select(t => new { t.SourceType, t.SourceLineId, t.Type })
                .ToListAsync(ct))
            .Select(t => (t.SourceType, t.SourceLineId, t.Type)).ToHashSet();
        var pending = movements.Where(m => !existing.Contains((m.SourceType, m.SourceLineId, m.Type))).ToList();
        var skipped = movements.Count - pending.Count;
        if (pending.Count == 0)
        {
            return new PostingResult(0, skipped);
        }

        // 3. Apply each movement to its (tracked) balance and record the result.
        var balances = await db.InventoryBalances.Where(b => lockedIds.Contains(b.Id)).ToListAsync(ct);
        var allowNegative = await AllowNegativeStockAsync(ct);
        var now = clock.UtcNow;

        foreach (var m in pending)
        {
            var balance = balances.FirstOrDefault(b => b.ProductId == m.ProductId && b.WarehouseId == m.WarehouseId && b.LocationId == m.LocationId);
            if (balance is null)
            {
                balance = new InventoryBalance(m.ProductId, m.WarehouseId, m.LocationId);
                db.InventoryBalances.Add(balance);
                balances.Add(balance);
            }
            var (unitCost, after) = balance.Apply(m.QtyBase, m.UnitCostBase, allowNegative, now);
            db.InventoryTransactions.Add(new InventoryTransaction(m.ProductId, m.WarehouseId, m.LocationId, m.Type,
                m.QtyBase, unitCost, after, m.SourceType, m.SourceId, m.SourceLineId, now, user.MembershipId));
        }
        return new PostingResult(pending.Count, skipped);
    }

    private async Task<bool> AllowNegativeStockAsync(CancellationToken ct)
    {
        var value = await db.OrganizationSettings.AsNoTracking()
            .Where(s => s.Key == AllowNegativeStockSetting)
            .Select(s => s.ValueJson)
            .FirstOrDefaultAsync(ct);
        if (value is null) return false;
        // Settings hold JSON objects: {"value": true}.
        using var json = System.Text.Json.JsonDocument.Parse(value);
        return json.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
            && json.RootElement.TryGetProperty("value", out var flag)
            && flag.ValueKind == System.Text.Json.JsonValueKind.True;
    }

    private async Task<IReadOnlyList<StockMovement>> PrepareGoodsReceiptAsync(Guid goodsReceiptId, string number, CancellationToken ct)
    {
        var receipt = await db.GoodsReceipts.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == goodsReceiptId, ct)
            ?? throw new DomainException("receipt.not-found", "Goods receipt not found.");
        if (receipt.Status == GoodsReceiptStatus.Posted)
        {
            return []; // already posted: nothing to do
        }

        var order = await db.PurchaseOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == receipt.PurchaseOrderId, ct)
            ?? throw new DomainException("receipt.order", "The purchase order of this receipt was not found.");

        receipt.Post(number);

        var movements = new List<StockMovement>();
        var fulfilments = new List<(Guid RequestLineId, decimal BaseQty)>();
        foreach (var line in receipt.Lines)
        {
            var orderLine = order.Lines.FirstOrDefault(l => l.Id == line.PurchaseOrderLineId)
                ?? throw new DomainException("receipt.order-line", "A receipt line points to a line of another order.");
            if (line.AcceptedBaseQty == 0)
            {
                continue; // everything damaged: nothing to stock or receive; the claim lives on the receipt
            }

            order.RecordReceipt(orderLine.LineNo, line.AcceptedBaseQty);

            if (orderLine.ProductId is { } productId)
            {
                movements.Add(new StockMovement(productId, receipt.WarehouseId, null, InventoryTransactionType.Receipt,
                    line.AcceptedBaseQty, BaseUnitCost(order, orderLine), InventorySourceType.GoodsReceipt, receipt.Id, line.Id));
            }
            if (orderLine.RequestLineId is { } requestLineId)
            {
                fulfilments.Add((requestLineId, line.AcceptedBaseQty));
            }
        }

        await FulfilRequestsAsync(fulfilments, ct);
        return movements;
    }

    /// <summary>Net unit price (after discount, before tax) per base unit, converted to the base currency.</summary>
    internal static decimal BaseUnitCost(PurchaseOrder order, PurchaseOrderLine line) =>
        decimal.Round(line.UnitPrice * (1m - line.DiscountPercent / 100m) / line.FactorToBase * order.ExchangeRate, 6, MidpointRounding.ToEven);

    private async Task FulfilRequestsAsync(List<(Guid RequestLineId, decimal BaseQty)> fulfilments, CancellationToken ct)
    {
        if (fulfilments.Count == 0)
        {
            return;
        }
        var requestLineIds = fulfilments.Select(f => f.RequestLineId).Distinct().ToList();
        var requestIds = await db.RequestLines.Where(l => requestLineIds.Contains(l.Id)).Select(l => l.RequestId).Distinct().ToListAsync(ct);
        var requests = await db.Requests.Include(r => r.Lines).Where(r => requestIds.Contains(r.Id)).ToListAsync(ct);

        foreach (var (requestLineId, baseQty) in fulfilments)
        {
            var request = requests.FirstOrDefault(r => r.Lines.Any(l => l.Id == requestLineId));
            if (request is null || request.Status is not (RequestStatus.Approved or RequestStatus.PartiallyFulfilled))
            {
                continue; // a closed or cancelled request does not block receiving the goods
            }
            var requestLine = request.Lines.First(l => l.Id == requestLineId);
            var qty = Math.Min(baseQty, requestLine.OutstandingBaseQty);
            if (qty > 0)
            {
                request.RecordFulfilment(requestLine.LineNo, qty);
            }
        }
    }
}
