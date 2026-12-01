using SmartProcure.Domain.Common;
using SmartProcure.Domain.Inventory;

namespace SmartProcure.Domain.Tests;

public class InventoryBalanceTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    private static InventoryBalance NewBalance() => new(Guid.NewGuid(), Guid.NewGuid(), null);

    [Fact]
    public void Receipts_build_a_weighted_average_and_issues_are_valued_at_it()
    {
        var balance = NewBalance();
        Assert.Equal((2m, 10m), balance.Apply(10m, 2m, allowNegative: false, Now));
        Assert.Equal((4m, 40m), balance.Apply(30m, 4m, allowNegative: false, Now));
        Assert.Equal(3.5m, balance.AverageUnitCostBase);

        var (cost, after) = balance.Apply(-15m, null, allowNegative: false, Now);
        Assert.Equal(3.5m, cost);
        Assert.Equal(25m, after);
        Assert.Equal(3.5m, balance.AverageUnitCostBase); // issues never change the average
        Assert.Equal(Now, balance.LastMovementAt);
    }

    [Fact]
    public void Issuing_more_than_on_hand_is_refused_unless_negative_stock_is_allowed()
    {
        var balance = NewBalance();
        balance.Apply(5m, 1m, false, Now);

        Assert.Equal("stock.insufficient", Assert.Throws<DomainException>(() => balance.Apply(-6m, null, false, Now)).Code);
        Assert.Equal(5m, balance.OnHandQty);

        Assert.Equal(-1m, balance.Apply(-6m, null, allowNegative: true, Now).BalanceAfter);
    }

    [Fact]
    public void A_receipt_into_negative_stock_restarts_the_average_at_its_cost()
    {
        var balance = NewBalance();
        balance.Apply(-4m, null, allowNegative: true, Now);
        balance.Apply(10m, 7m, false, Now);
        Assert.Equal(6m, balance.OnHandQty);
        Assert.Equal(7m, balance.AverageUnitCostBase);
    }

    [Fact]
    public void Reservations_cannot_exceed_available_stock()
    {
        var balance = NewBalance();
        balance.Apply(10m, 1m, false, Now);
        balance.Reserve(8m);
        Assert.Equal(2m, balance.AvailableQty);
        Assert.Throws<DomainException>(() => balance.Reserve(3m));

        balance.ReleaseReservation(8m);
        Assert.Equal(10m, balance.AvailableQty);
    }

    [Fact]
    public void Zero_movements_are_refused() =>
        Assert.Throws<DomainException>(() => NewBalance().Apply(0m, null, false, Now));
}

public class InventoryDocumentTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(InventoryTransactionType.Receipt, -1)]
    [InlineData(InventoryTransactionType.TransferIn, -1)]
    [InlineData(InventoryTransactionType.Issue, 1)]
    [InlineData(InventoryTransactionType.TransferOut, 1)]
    public void Movement_sign_must_match_its_type(InventoryTransactionType type, int qty) =>
        Assert.Throws<DomainException>(() => new InventoryTransaction(Guid.NewGuid(), Guid.NewGuid(), null, type, qty, 1m, 0m,
            InventorySourceType.StockIssue, Guid.NewGuid(), Guid.NewGuid(), Now, null));

    [Fact]
    public void Transfers_need_two_warehouses_and_ship_before_receiving()
    {
        var warehouse = Guid.NewGuid();
        Assert.Throws<DomainException>(() => new StockTransfer(warehouse, warehouse));

        var transfer = new StockTransfer(warehouse, Guid.NewGuid());
        transfer.AddLine(Guid.NewGuid(), 10m);
        Assert.Throws<DomainException>(() => transfer.Receive(new Dictionary<int, decimal>(), Now));

        transfer.Ship("TR-0001", Now);
        transfer.Receive(new Dictionary<int, decimal> { [1] = 9m }, Now);
        Assert.Equal(TransferStatus.Received, transfer.Status);
        Assert.Equal(9m, transfer.Lines.Single().ReceivedQty);
    }

    [Fact]
    public void Adjustments_only_take_a_cost_on_positive_lines()
    {
        var adjustment = new StockAdjustment(Guid.NewGuid(), AdjustmentReason.Damage);
        Assert.Throws<DomainException>(() => adjustment.AddLine(Guid.NewGuid(), -2m, 5m));
        adjustment.AddLine(Guid.NewGuid(), -2m);
        adjustment.Post("ADJ-0001", Now);
        Assert.Throws<DomainException>(() => adjustment.AddLine(Guid.NewGuid(), 1m));
    }

    [Fact]
    public void Counts_need_every_line_counted_and_post_only_the_variances()
    {
        var count = new StockCount("CNT-0001", Guid.NewGuid(), Now);
        var exact = count.AddLine(Guid.NewGuid(), null, 10m);
        var short_ = count.AddLine(Guid.NewGuid(), null, 5m);
        count.StartCounting();
        count.RecordCount(exact.ProductId, null, 10m);
        Assert.Throws<DomainException>(count.SubmitForReview);

        count.RecordCount(short_.ProductId, null, 3m);
        count.SubmitForReview();
        var variances = count.Post(Now);

        Assert.Equal(short_, Assert.Single(variances));
        Assert.Equal(-2m, short_.Variance);
    }

    [Fact]
    public void Receipt_lines_must_balance_and_explain_discrepancies()
    {
        var receipt = new GoodsReceipt(Guid.NewGuid(), Guid.NewGuid(), Now);
        Assert.Equal("receipt-line.balance", Assert.Throws<DomainException>(() =>
            receipt.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, 10m, 9m, 0m, 0m)).Code);
        Assert.Equal("receipt-line.note", Assert.Throws<DomainException>(() =>
            receipt.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, 10m, 9m, 1m, 0m)).Code);

        var line = receipt.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 24m, 2m, 1.5m, 0.5m, 1m, "Short and damaged");
        Assert.Equal(36m, line.AcceptedBaseQty);

        receipt.Post("GRN-0001");
        Assert.Throws<DomainException>(() => receipt.SetNotes("late"));
    }

    [Fact]
    public void Reorder_suggestions_are_handled_once()
    {
        var suggestion = new ReorderSuggestion(Guid.NewGuid(), Guid.NewGuid(), 20m, null);
        suggestion.ConvertTo(Guid.NewGuid());
        Assert.Equal(ReorderSuggestionStatus.Converted, suggestion.Status);
        Assert.Throws<DomainException>(suggestion.Dismiss);
    }
}
