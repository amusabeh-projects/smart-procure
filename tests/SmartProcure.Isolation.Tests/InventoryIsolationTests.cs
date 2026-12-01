using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Procurement;

namespace SmartProcure.Isolation.Tests;

// Inventory schema (Phase 2 spec 4.7) and the stock posting service (spec 5.3).
// Each posting test uses its own product, so the order the tests run in does not matter.

[Collection(SqlServerCollection.Name)]
public sealed class InventoryIsolationTests(SqlServerFixture db)
{
    [Fact] // 6
    public async Task Alpha_cannot_see_Beta_stock_movements_or_receipts()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        Assert.Null(await alpha.InventoryBalances.FirstOrDefaultAsync(b => b.Id == db.BetaInventory.BalanceId));
        Assert.False(await alpha.InventoryTransactions.AnyAsync(t => t.SourceId == db.BetaInventory.GoodsReceiptId));
        Assert.Null(await alpha.GoodsReceipts.FirstOrDefaultAsync(r => r.Id == db.BetaInventory.GoodsReceiptId));
        Assert.Equal(1, await alpha.GoodsReceipts.CountAsync(r => r.Number == "GRN-0001")); // its own one only
    }

    [Fact]
    public async Task Seeded_receipt_put_its_stock_and_cost_on_the_balance_and_the_order()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var balance = await alpha.InventoryBalances.SingleAsync(b => b.Id == db.AlphaInventory.BalanceId);
        Assert.Equal(50m, balance.OnHandQty);
        Assert.Equal(50m, balance.AvailableQty); // computed column
        Assert.Equal(2m, balance.AverageUnitCostBase);

        var movement = await alpha.InventoryTransactions.SingleAsync(t => t.SourceId == db.AlphaInventory.GoodsReceiptId);
        Assert.Equal(InventoryTransactionType.Receipt, movement.Type);
        Assert.Equal(50m, movement.BalanceAfterQty);
        Assert.Equal(100m, movement.ValueBase);

        var order = await alpha.PurchaseOrders.Include(o => o.Lines).SingleAsync(o => o.Id == db.AlphaInventory.PurchaseOrderId);
        Assert.Equal(PurchaseOrderStatus.Received, order.Status);
        Assert.Equal(50m, order.Lines.Single().ReceivedBaseQty);
    }

    [Theory]
    [InlineData("UPDATE inventory.InventoryTransactions SET QtyBase = 999 WHERE TenantId = @mine;")]
    [InlineData("DELETE FROM inventory.InventoryTransactions WHERE TenantId = @mine;")]
    public async Task Stock_movements_are_append_only_for_the_tenant_principal(string sql)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql, ("@mine", db.AlphaId)));
        Assert.Equal(229, ex.Number); // permission denied
    }

    [Fact] // 10
    public async Task Composite_fk_rejects_an_Alpha_receipt_for_a_Beta_order()
    {
        var sql = """
            INSERT INTO inventory.GoodsReceipts (Id, TenantId, PurchaseOrderId, WarehouseId, ReceivedAt, Status, CreatedAt)
            VALUES (NEWID(), @mine, @theirOrder, @myWarehouse, SYSUTCDATETIME(), 1, SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql,
            ("@mine", db.AlphaId), ("@theirOrder", db.BetaInventory.PurchaseOrderId), ("@myWarehouse", db.AlphaInventory.WarehouseId)));
        Assert.Equal(547, ex.Number);
    }

    [Fact]
    public async Task Posting_a_Beta_product_from_Alpha_is_rejected()
    {
        var (context, posting) = db.NewPostingService(db.AlphaId);
        await using (context)
        {
            var move = Receipt(db.Beta.ProductId, db.AlphaInventory.WarehouseId, 5m, 1m);
            await Assert.ThrowsAsync<DbUpdateException>(() => posting.PostAsync([move]));
        }
        await using var beta = db.NewAppContext(db.BetaId);
        Assert.Equal(50m, (await beta.InventoryBalances.SingleAsync(b => b.Id == db.BetaInventory.BalanceId)).OnHandQty);
    }

    [Fact]
    public async Task Posting_twice_is_idempotent()
    {
        var productId = await NewProductAsync();
        var move = Receipt(productId, db.AlphaInventory.WarehouseId, 10m, 3m);

        var (context, posting) = db.NewPostingService(db.AlphaId);
        await using (context)
        {
            Assert.Equal(new PostingResult(1, 0), await posting.PostAsync([move]));
            Assert.Equal(new PostingResult(0, 1), await posting.PostAsync([move])); // a retry
        }

        await using var check = db.NewAppContext(db.AlphaId);
        Assert.Equal(10m, (await check.InventoryBalances.SingleAsync(b => b.ProductId == productId)).OnHandQty);
        Assert.Equal(1, await check.InventoryTransactions.CountAsync(t => t.ProductId == productId));
    }

    [Fact]
    public async Task Posting_a_posted_goods_receipt_again_does_nothing()
    {
        var (context, posting) = db.NewPostingService(db.AlphaId);
        await using (context)
        {
            Assert.Equal(new PostingResult(0, 0), await posting.PostGoodsReceiptAsync(db.AlphaInventory.GoodsReceiptId, "GRN-9999"));
        }
        await using var check = db.NewAppContext(db.AlphaId);
        Assert.Equal("GRN-0001", (await check.GoodsReceipts.SingleAsync(r => r.Id == db.AlphaInventory.GoodsReceiptId)).Number);
        Assert.Equal(1, await check.InventoryTransactions.CountAsync(t => t.SourceId == db.AlphaInventory.GoodsReceiptId));
    }

    [Fact]
    public async Task Receipts_update_the_weighted_average_and_issues_use_it()
    {
        var productId = await NewProductAsync();
        var warehouse = db.AlphaInventory.WarehouseId;

        var (context, posting) = db.NewPostingService(db.AlphaId);
        await using (context)
        {
            await posting.PostAsync([Receipt(productId, warehouse, 10m, 2m)]);
            await posting.PostAsync([Receipt(productId, warehouse, 30m, 4m)]); // (10×2 + 30×4) / 40 = 3.5
            await posting.PostAsync([Movement(productId, warehouse, InventoryTransactionType.Issue, -15m)]);
        }

        await using var check = db.NewAppContext(db.AlphaId);
        var balance = await check.InventoryBalances.SingleAsync(b => b.ProductId == productId);
        Assert.Equal(25m, balance.OnHandQty);
        Assert.Equal(3.5m, balance.AverageUnitCostBase);
        var issue = await check.InventoryTransactions.SingleAsync(t => t.ProductId == productId && t.Type == InventoryTransactionType.Issue);
        Assert.Equal(3.5m, issue.UnitCostBase);
        Assert.Equal(-52.5m, issue.ValueBase);
        Assert.Equal(25m, issue.BalanceAfterQty);
    }

    [Fact]
    public async Task Issuing_more_than_on_hand_is_refused_and_writes_nothing()
    {
        var productId = await NewProductAsync();
        var warehouse = db.AlphaInventory.WarehouseId;

        var (context, posting) = db.NewPostingService(db.AlphaId);
        await using (context)
        {
            await posting.PostAsync([Receipt(productId, warehouse, 5m, 1m)]);
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                posting.PostAsync([Movement(productId, warehouse, InventoryTransactionType.Issue, -6m)]));
            Assert.Equal("stock.insufficient", ex.Code);
        }

        await using var check = db.NewAppContext(db.AlphaId);
        Assert.Equal(5m, (await check.InventoryBalances.SingleAsync(b => b.ProductId == productId)).OnHandQty);
        Assert.Equal(1, await check.InventoryTransactions.CountAsync(t => t.ProductId == productId));
    }

    [Fact]
    public async Task Concurrent_postings_on_one_balance_are_serialized()
    {
        var productId = await NewProductAsync();
        var warehouse = db.AlphaInventory.WarehouseId;

        // Eight receipts of 10 at once, each on its own context and connection, racing to create the same balance row.
        await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            var (context, posting) = db.NewPostingService(db.AlphaId);
            await using (context)
            {
                await posting.PostAsync([Receipt(productId, warehouse, 10m, 1m)]);
            }
        }));

        await using var check = db.NewAppContext(db.AlphaId);
        Assert.Equal(80m, (await check.InventoryBalances.SingleAsync(b => b.ProductId == productId)).OnHandQty);
        var after = await check.InventoryTransactions.Where(t => t.ProductId == productId)
            .OrderBy(t => t.BalanceAfterQty).Select(t => t.BalanceAfterQty).ToListAsync();
        Assert.Equal(Enumerable.Range(1, 8).Select(i => i * 10m), after); // no lost update: 10, 20, … 80
    }

    [Fact]
    public async Task Goods_receipt_receives_the_order_and_fulfils_the_approved_request()
    {
        Guid requestId, orderId, receiptId, productId = await NewProductAsync(); // the seeded product's balance stays at 50
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var seeded = await alpha.Requests.AsNoTracking().SingleAsync(r => r.Id == db.AlphaProcurement.RequestId);
            var request = new Request(seeded.RequestTypeVersionId, seeded.RequesterId, seeded.BranchId, "SAR", 1m);
            var requestLine = request.AddLine(productId, "Paper cups", db.Alpha.UnitId, 20m, 1m);
            request.Submit("REQ-INV-0001", DateTime.UtcNow);
            request.StartApproval();
            request.Approve(DateTime.UtcNow);

            // Ordered in cartons of 10 at 50 USD with 10% discount, rate 3.75: (50 × 0.9) / 10 × 3.75 = 16.875 SAR per piece.
            var order = new PurchaseOrder(db.Alpha.SupplierId, seeded.BranchId, "USD", 3.75m);
            var orderLine = order.AddLine(productId, requestLine.Id, "Paper cups (carton)", db.Alpha.UnitId, 3m, 10m, 50m, discountPercent: 10m);
            order.Issue("PO-INV-0002", DateTime.UtcNow);

            // 2 cartons arrive, 1.5 good and 0.5 damaged.
            var receipt = new GoodsReceipt(order.Id, db.AlphaInventory.WarehouseId, DateTime.UtcNow);
            receipt.AddLine(orderLine.Id, productId, db.Alpha.UnitId, 10m, 2m, 1.5m, 0.5m, 0m, "Half a carton crushed");

            alpha.Requests.Add(request);
            alpha.PurchaseOrders.Add(order);
            alpha.GoodsReceipts.Add(receipt);
            await alpha.SaveChangesAsync();
            (requestId, orderId, receiptId) = (request.Id, order.Id, receipt.Id);
        }

        var (context, posting) = db.NewPostingService(db.AlphaId);
        await using (context)
        {
            Assert.Equal(new PostingResult(1, 0), await posting.PostGoodsReceiptAsync(receiptId, "GRN-0002"));
        }

        await using var check = db.NewAppContext(db.AlphaId);
        var movement = await check.InventoryTransactions.SingleAsync(t => t.SourceId == receiptId);
        Assert.Equal(15m, movement.QtyBase);
        Assert.Equal(16.875m, movement.UnitCostBase);

        var savedOrder = await check.PurchaseOrders.Include(o => o.Lines).SingleAsync(o => o.Id == orderId);
        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, savedOrder.Status);
        Assert.Equal(15m, savedOrder.Lines.Single().ReceivedBaseQty);

        var savedRequest = await check.Requests.Include(r => r.Lines).SingleAsync(r => r.Id == requestId);
        Assert.Equal(RequestStatus.PartiallyFulfilled, savedRequest.Status);
        Assert.Equal(15m, savedRequest.Lines.Single().FulfilledBaseQty);
    }

    [Fact]
    public async Task Only_one_open_reorder_suggestion_per_product_and_warehouse()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        alpha.ReorderSuggestions.Add(new ReorderSuggestion(db.Alpha.ProductId, db.AlphaInventory.WarehouseId, 10m, null));
        alpha.ReorderSuggestions.Add(new ReorderSuggestion(db.Alpha.ProductId, db.AlphaInventory.WarehouseId, 12m, null));
        await Assert.ThrowsAsync<DbUpdateException>(() => alpha.SaveChangesAsync());
    }

    private static StockMovement Receipt(Guid productId, Guid warehouseId, decimal qty, decimal unitCost) =>
        new(productId, warehouseId, null, InventoryTransactionType.Receipt, qty, unitCost,
            InventorySourceType.GoodsReceipt, Guid.NewGuid(), Guid.NewGuid());

    private static StockMovement Movement(Guid productId, Guid warehouseId, InventoryTransactionType type, decimal qty) =>
        new(productId, warehouseId, null, type, qty, null, InventorySourceType.StockIssue, Guid.NewGuid(), Guid.NewGuid());

    private async Task<Guid> NewProductAsync()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var categoryId = await alpha.ProductCategories.Select(c => c.Id).FirstAsync();
        var product = new Product($"ALPHA-INV-{Guid.NewGuid():N}"[..30], TranslatedText.Of("en", "Stock test"), categoryId, db.Alpha.UnitId, ProductType.Stock);
        alpha.Products.Add(product);
        await alpha.SaveChangesAsync();
        return product.Id;
    }

    private async Task ExecuteAsTenantAsync(Guid sessionTenant, string sql, params (string Name, Guid Value)[] parameters)
    {
        await using var connection = new SqlConnection(db.TenantConnectionString);
        await connection.OpenAsync();
        await using (var set = new SqlCommand("EXEC sys.sp_set_session_context @key = N'TenantId', @value = @tid, @read_only = 1;", connection))
        {
            set.Parameters.Add(new SqlParameter("@tid", System.Data.SqlDbType.UniqueIdentifier) { Value = sessionTenant });
            await set.ExecuteNonQueryAsync();
        }
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }
}
