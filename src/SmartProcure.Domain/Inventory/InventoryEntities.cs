using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Inventory;

// Inventory schema (Phase 2 spec 4.7). Every stock change is one append-only InventoryTransaction
// written by the posting service (spec 5.3); InventoryBalance is the running total it keeps.
// All quantities are in the product's base unit.

public enum InventoryTransactionType : byte
{
    Receipt = 1,
    Issue = 2,
    TransferOut = 3,
    TransferIn = 4,
    Adjustment = 5,
    CountVariance = 6,
}

/// <summary>Which document caused a stock movement. With the source line and the type, it makes a posting idempotent.</summary>
public enum InventorySourceType : byte
{
    GoodsReceipt = 1,
    StockIssue = 2,
    StockTransfer = 3,
    StockAdjustment = 4,
    StockCount = 5,
    Request = 6,
}

public enum TransferStatus : byte
{
    Draft = 1,
    InTransit = 2,
    Received = 3,
    Cancelled = 4,
}

public enum AdjustmentReason : byte
{
    Damage = 1,
    Expiry = 2,
    Correction = 3,
    Theft = 4,
    Other = 5,
}

public enum AdjustmentStatus : byte
{
    Draft = 1,
    Posted = 2,
}

public enum CountStatus : byte
{
    Open = 1,
    Counting = 2,
    Review = 3,
    Posted = 4,
}

public enum ReservationStatus : byte
{
    Active = 1,
    Consumed = 2,
    Released = 3,
}

public enum GoodsReceiptStatus : byte
{
    Draft = 1,
    Posted = 2,
    Cancelled = 3,
}

public enum ReorderSuggestionStatus : byte
{
    Open = 1,
    Converted = 2,
    Dismissed = 3,
}

internal static class Stock
{
    public static decimal Round(decimal value) => decimal.Round(value, 4, MidpointRounding.ToEven);

    public static void Positive(decimal value, string code)
    {
        if (value <= 0)
        {
            throw new DomainException(code, "Quantity must be greater than zero.");
        }
    }

    public static string Number(string number, string code)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new DomainException(code, "A document number is required.");
        }
        return number.Trim();
    }
}

// ---------------------------------------------------------------- Balances and transactions

/// <summary>
/// Stock on hand for one product in one warehouse (and optionally one bin). Changed only by
/// <see cref="Apply"/>, called by the posting service while it holds an update lock on this row.
/// </summary>
public sealed class InventoryBalance : AggregateRoot
{
    private InventoryBalance() { }

    public InventoryBalance(Guid productId, Guid warehouseId, Guid? locationId)
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        LocationId = locationId;
    }

    public Guid ProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? LocationId { get; private set; }

    /// <summary>Reserved for lots and expiry (deferred after the MVP); always null today.</summary>
    public Guid? LotId { get; private set; }

    public decimal OnHandQty { get; private set; }
    public decimal ReservedQty { get; private set; }

    /// <summary>Persisted computed column: OnHandQty - ReservedQty.</summary>
    public decimal AvailableQty { get; private set; }

    /// <summary>Weighted average cost per base unit, in the organization's base currency (6 decimals).</summary>
    public decimal AverageUnitCostBase { get; private set; }

    public DateTime? LastMovementAt { get; private set; }

    /// <summary>
    /// Applies a signed movement and returns the unit cost used and the balance after it.
    /// Receipts (positive quantity with a cost) update the weighted average; outgoing movements are
    /// valued at the current average. Reservations are checked when they are made, not here, so an
    /// issue that consumes a reservation can use the reserved stock.
    /// </summary>
    public (decimal UnitCostBase, decimal BalanceAfter) Apply(decimal qtyBase, decimal? unitCostBase, bool allowNegative, DateTime at)
    {
        if (qtyBase == 0)
        {
            throw new DomainException("stock.zero", "A stock movement cannot be zero.");
        }
        var after = OnHandQty + qtyBase;
        if (after < 0 && !allowNegative)
        {
            throw new DomainException("stock.insufficient",
                $"Not enough stock: {OnHandQty} on hand, {-qtyBase} requested.");
        }

        decimal cost;
        if (qtyBase > 0 && unitCostBase is { } incoming)
        {
            if (incoming < 0)
            {
                throw new DomainException("stock.cost", "Unit cost cannot be negative.");
            }
            // newAvg = (onHand × avg + qty × cost) / (onHand + qty); a negative or empty balance restarts at the incoming cost.
            AverageUnitCostBase = OnHandQty > 0 && after > 0
                ? decimal.Round((OnHandQty * AverageUnitCostBase + qtyBase * incoming) / after, 6, MidpointRounding.ToEven)
                : incoming;
            cost = incoming;
        }
        else
        {
            cost = AverageUnitCostBase;
        }

        OnHandQty = Stock.Round(after);
        AvailableQty = OnHandQty - ReservedQty;
        LastMovementAt = at;
        return (cost, OnHandQty);
    }

    public void Reserve(decimal qtyBase)
    {
        Stock.Positive(qtyBase, "stock.reserve");
        if (qtyBase > OnHandQty - ReservedQty)
        {
            throw new DomainException("stock.reserve", $"Only {OnHandQty - ReservedQty} is available to reserve.");
        }
        ReservedQty += qtyBase;
        AvailableQty = OnHandQty - ReservedQty;
    }

    public void ReleaseReservation(decimal qtyBase)
    {
        Stock.Positive(qtyBase, "stock.release");
        ReservedQty = Math.Max(0, ReservedQty - qtyBase);
        AvailableQty = OnHandQty - ReservedQty;
    }
}

/// <summary>One stock movement. Append-only: app_tenant is denied UPDATE and DELETE.</summary>
[NotAudited] // it is the stock history itself
public sealed class InventoryTransaction : TenantEntity
{
    private InventoryTransaction() { }

    public InventoryTransaction(Guid productId, Guid warehouseId, Guid? locationId, InventoryTransactionType type,
        decimal qtyBase, decimal unitCostBase, decimal balanceAfterQty,
        InventorySourceType sourceType, Guid sourceId, Guid sourceLineId, DateTime postedAt, Guid? postedBy)
    {
        var expectsIncrease = type is InventoryTransactionType.Receipt or InventoryTransactionType.TransferIn;
        var expectsDecrease = type is InventoryTransactionType.Issue or InventoryTransactionType.TransferOut;
        if (qtyBase == 0 || (expectsIncrease && qtyBase < 0) || (expectsDecrease && qtyBase > 0))
        {
            throw new DomainException("stock.sign", $"{type} movements must be {(expectsIncrease ? "positive" : "negative")}.");
        }
        ProductId = productId;
        WarehouseId = warehouseId;
        LocationId = locationId;
        Type = type;
        QtyBase = qtyBase;
        UnitCostBase = unitCostBase;
        ValueBase = decimal.Round(qtyBase * unitCostBase, 4, MidpointRounding.ToEven);
        BalanceAfterQty = balanceAfterQty;
        SourceType = sourceType;
        SourceId = sourceId;
        SourceLineId = sourceLineId;
        PostedAt = postedAt;
        PostedBy = postedBy;
    }

    public Guid ProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? LocationId { get; private set; }
    public InventoryTransactionType Type { get; private set; }

    /// <summary>Signed: positive adds stock, negative removes it.</summary>
    public decimal QtyBase { get; private set; }

    public decimal UnitCostBase { get; private set; }
    public decimal ValueBase { get; private set; }
    public decimal BalanceAfterQty { get; private set; }
    public InventorySourceType SourceType { get; private set; }
    public Guid SourceId { get; private set; }
    public Guid SourceLineId { get; private set; }
    public DateTime PostedAt { get; private set; }
    public Guid? PostedBy { get; private set; }
}

// ---------------------------------------------------------------- Transfers

public sealed class StockTransfer : AggregateRoot
{
    private readonly List<StockTransferLine> _lines = [];

    private StockTransfer() { }

    public StockTransfer(Guid fromWarehouseId, Guid toWarehouseId)
    {
        if (fromWarehouseId == toWarehouseId)
        {
            throw new DomainException("transfer.same-warehouse", "A transfer needs two different warehouses.");
        }
        FromWarehouseId = fromWarehouseId;
        ToWarehouseId = toWarehouseId;
        Status = TransferStatus.Draft;
    }

    /// <summary>Assigned when the goods are shipped.</summary>
    public string? Number { get; private set; }

    public Guid FromWarehouseId { get; private set; }
    public Guid ToWarehouseId { get; private set; }
    public TransferStatus Status { get; private set; }
    public DateTime? ShippedAt { get; private set; }
    public DateTime? ReceivedAt { get; private set; }

    public IReadOnlyList<StockTransferLine> Lines => _lines.OrderBy(l => l.LineNo).ToList();

    public StockTransferLine AddLine(Guid productId, decimal qtyBase)
    {
        EnsureStatus(TransferStatus.Draft);
        var line = new StockTransferLine(Id, _lines.Count == 0 ? 1 : _lines.Max(l => l.LineNo) + 1, productId, qtyBase);
        _lines.Add(line);
        return line;
    }

    /// <summary>Goods leave the source warehouse (the caller posts TransferOut movements).</summary>
    public void Ship(string number, DateTime at)
    {
        EnsureStatus(TransferStatus.Draft);
        if (_lines.Count == 0)
        {
            throw new DomainException("transfer.no-lines", "Add at least one line.");
        }
        Number = Stock.Number(number, "transfer.number");
        Status = TransferStatus.InTransit;
        ShippedAt = at;
    }

    /// <summary>Goods arrive (the caller posts TransferIn movements for the received quantities).</summary>
    public void Receive(IReadOnlyDictionary<int, decimal> receivedByLine, DateTime at)
    {
        EnsureStatus(TransferStatus.InTransit);
        foreach (var line in _lines)
        {
            line.Receive(receivedByLine.TryGetValue(line.LineNo, out var qty) ? qty : line.Qty);
        }
        Status = TransferStatus.Received;
        ReceivedAt = at;
    }

    public void Cancel()
    {
        EnsureStatus(TransferStatus.Draft);
        Status = TransferStatus.Cancelled;
    }

    private void EnsureStatus(TransferStatus expected)
    {
        if (Status != expected)
        {
            throw new DomainException("transfer.status", $"Expected status {expected} but the transfer is {Status}.");
        }
    }
}

public sealed class StockTransferLine : AuditableTenantEntity
{
    private StockTransferLine() { }

    internal StockTransferLine(Guid transferId, int lineNo, Guid productId, decimal qty)
    {
        Stock.Positive(qty, "transfer-line.qty");
        TransferId = transferId;
        LineNo = lineNo;
        ProductId = productId;
        Qty = Stock.Round(qty);
    }

    public Guid TransferId { get; private set; }
    public int LineNo { get; private set; }
    public Guid ProductId { get; private set; }

    /// <summary>Shipped quantity, base units.</summary>
    public decimal Qty { get; private set; }

    /// <summary>Arrived quantity; the difference to Qty is a transit loss to adjust.</summary>
    public decimal ReceivedQty { get; private set; }

    internal void Receive(decimal qty)
    {
        if (qty < 0 || qty > Qty)
        {
            throw new DomainException("transfer-line.receive", $"Line {LineNo}: receive between 0 and {Qty}.");
        }
        ReceivedQty = qty;
    }
}

// ---------------------------------------------------------------- Adjustments

public sealed class StockAdjustment : AggregateRoot
{
    private readonly List<StockAdjustmentLine> _lines = [];

    private StockAdjustment() { }

    public StockAdjustment(Guid warehouseId, AdjustmentReason reason)
    {
        WarehouseId = warehouseId;
        Reason = reason;
        Status = AdjustmentStatus.Draft;
    }

    /// <summary>Assigned when posted.</summary>
    public string? Number { get; private set; }

    public Guid WarehouseId { get; private set; }
    public AdjustmentReason Reason { get; private set; }
    public AdjustmentStatus Status { get; private set; }
    public DateTime? PostedAt { get; private set; }

    public IReadOnlyList<StockAdjustmentLine> Lines => _lines.OrderBy(l => l.LineNo).ToList();

    /// <summary>A signed change: negative writes stock off, positive adds found stock (optionally at a cost).</summary>
    public StockAdjustmentLine AddLine(Guid productId, decimal qtyDelta, decimal? unitCostBase = null)
    {
        EnsureDraft();
        var line = new StockAdjustmentLine(Id, _lines.Count == 0 ? 1 : _lines.Max(l => l.LineNo) + 1, productId, qtyDelta, unitCostBase);
        _lines.Add(line);
        return line;
    }

    public void Post(string number, DateTime at)
    {
        EnsureDraft();
        if (_lines.Count == 0)
        {
            throw new DomainException("adjustment.no-lines", "Add at least one line.");
        }
        Number = Stock.Number(number, "adjustment.number");
        Status = AdjustmentStatus.Posted;
        PostedAt = at;
    }

    private void EnsureDraft()
    {
        if (Status != AdjustmentStatus.Draft)
        {
            throw new DomainException("adjustment.posted", "A posted adjustment cannot be changed.");
        }
    }
}

public sealed class StockAdjustmentLine : AuditableTenantEntity
{
    private StockAdjustmentLine() { }

    internal StockAdjustmentLine(Guid adjustmentId, int lineNo, Guid productId, decimal qtyDelta, decimal? unitCostBase)
    {
        if (qtyDelta == 0)
        {
            throw new DomainException("adjustment-line.qty", "An adjustment line cannot be zero.");
        }
        if (unitCostBase < 0 || (qtyDelta < 0 && unitCostBase is not null))
        {
            throw new DomainException("adjustment-line.cost", "Only positive adjustments take a unit cost; write-offs use the average cost.");
        }
        AdjustmentId = adjustmentId;
        LineNo = lineNo;
        ProductId = productId;
        QtyDelta = Stock.Round(qtyDelta);
        UnitCostBase = unitCostBase;
    }

    public Guid AdjustmentId { get; private set; }
    public int LineNo { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal QtyDelta { get; private set; }
    public decimal? UnitCostBase { get; private set; }
}

// ---------------------------------------------------------------- Counts

/// <summary>A physical stock count. System quantities are frozen at the snapshot; posting writes the variances.</summary>
public sealed class StockCount : AggregateRoot
{
    private readonly List<StockCountLine> _lines = [];

    private StockCount() { }

    public StockCount(string number, Guid warehouseId, DateTime snapshotAt)
    {
        Number = Stock.Number(number, "count.number");
        WarehouseId = warehouseId;
        SnapshotAt = snapshotAt;
        Status = CountStatus.Open;
    }

    public string Number { get; private set; } = null!;
    public Guid WarehouseId { get; private set; }
    public CountStatus Status { get; private set; }
    public DateTime SnapshotAt { get; private set; }
    public DateTime? PostedAt { get; private set; }

    public IReadOnlyCollection<StockCountLine> Lines => _lines;

    public StockCountLine AddLine(Guid productId, Guid? locationId, decimal systemQty)
    {
        EnsureStatus(CountStatus.Open);
        if (_lines.Any(l => l.ProductId == productId && l.LocationId == locationId))
        {
            throw new DomainException("count.duplicate", "This product and location is already on the count.");
        }
        var line = new StockCountLine(Id, productId, locationId, systemQty);
        _lines.Add(line);
        return line;
    }

    public void StartCounting()
    {
        EnsureStatus(CountStatus.Open);
        Status = CountStatus.Counting;
    }

    public void RecordCount(Guid productId, Guid? locationId, decimal countedQty)
    {
        EnsureStatus(CountStatus.Counting);
        var line = _lines.FirstOrDefault(l => l.ProductId == productId && l.LocationId == locationId)
            ?? throw new DomainException("count.line-missing", "This product and location is not on the count.");
        line.Record(countedQty);
    }

    public void SubmitForReview()
    {
        EnsureStatus(CountStatus.Counting);
        if (_lines.Any(l => l.CountedQty is null))
        {
            throw new DomainException("count.incomplete", "Every line needs a counted quantity.");
        }
        Status = CountStatus.Review;
    }

    /// <summary>Lines with a variance become CountVariance movements (posted by the caller).</summary>
    public IReadOnlyList<StockCountLine> Post(DateTime at)
    {
        EnsureStatus(CountStatus.Review);
        Status = CountStatus.Posted;
        PostedAt = at;
        return _lines.Where(l => l.Variance != 0).ToList();
    }

    private void EnsureStatus(CountStatus expected)
    {
        if (Status != expected)
        {
            throw new DomainException("count.status", $"Expected status {expected} but the count is {Status}.");
        }
    }
}

public sealed class StockCountLine : AuditableTenantEntity
{
    private StockCountLine() { }

    internal StockCountLine(Guid countId, Guid productId, Guid? locationId, decimal systemQty)
    {
        CountId = countId;
        ProductId = productId;
        LocationId = locationId;
        SystemQty = Stock.Round(systemQty);
    }

    public Guid CountId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? LocationId { get; private set; }
    public decimal SystemQty { get; private set; }
    public decimal? CountedQty { get; private set; }

    /// <summary>Persisted computed column: CountedQty - SystemQty.</summary>
    public decimal? VarianceQty { get; private set; }

    public decimal Variance => CountedQty is { } counted ? counted - SystemQty : 0m;

    internal void Record(decimal countedQty)
    {
        if (countedQty < 0)
        {
            throw new DomainException("count-line.qty", "Counted quantity cannot be negative.");
        }
        CountedQty = Stock.Round(countedQty);
        VarianceQty = CountedQty - SystemQty;
    }
}

// ---------------------------------------------------------------- Reservations

/// <summary>Stock held for an approved request until it is issued or released.</summary>
public sealed class StockReservation : AuditableTenantEntity
{
    private StockReservation() { }

    public StockReservation(Guid productId, Guid warehouseId, decimal qty, InventorySourceType sourceType, Guid sourceLineId, DateTime? expiresAt)
    {
        Stock.Positive(qty, "reservation.qty");
        ProductId = productId;
        WarehouseId = warehouseId;
        Qty = Stock.Round(qty);
        SourceType = sourceType;
        SourceLineId = sourceLineId;
        ExpiresAt = expiresAt;
        Status = ReservationStatus.Active;
    }

    public Guid ProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public decimal Qty { get; private set; }
    public InventorySourceType SourceType { get; private set; }
    public Guid SourceLineId { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime? ExpiresAt { get; private set; }

    public void Consume() => Close(ReservationStatus.Consumed);
    public void Release() => Close(ReservationStatus.Released);

    private void Close(ReservationStatus status)
    {
        if (Status != ReservationStatus.Active)
        {
            throw new DomainException("reservation.closed", "This reservation is no longer active.");
        }
        Status = status;
    }
}

// ---------------------------------------------------------------- Goods receiving

public sealed class GoodsReceipt : AggregateRoot
{
    private readonly List<GoodsReceiptLine> _lines = [];

    private GoodsReceipt() { }

    public GoodsReceipt(Guid purchaseOrderId, Guid warehouseId, DateTime receivedAt, string? deliveryNoteNo = null)
    {
        PurchaseOrderId = purchaseOrderId;
        WarehouseId = warehouseId;
        ReceivedAt = receivedAt;
        DeliveryNoteNo = string.IsNullOrWhiteSpace(deliveryNoteNo) ? null : deliveryNoteNo.Trim();
        Status = GoodsReceiptStatus.Draft;
    }

    /// <summary>Assigned when posted.</summary>
    public string? Number { get; private set; }

    public Guid PurchaseOrderId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public string? DeliveryNoteNo { get; private set; }
    public DateTime ReceivedAt { get; private set; }
    public GoodsReceiptStatus Status { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<GoodsReceiptLine> Lines => _lines;

    /// <summary>
    /// Records what arrived for one PO line, in the unit it arrived in. Only accepted goods go to stock;
    /// damaged and missing quantities are kept for the supplier claim.
    /// </summary>
    public GoodsReceiptLine AddLine(Guid purchaseOrderLineId, Guid? productId, Guid receivedUnitId, decimal factorToBase,
        decimal receivedQty, decimal acceptedQty, decimal damagedQty, decimal missingQty, string? discrepancyNote = null)
    {
        EnsureDraft();
        if (_lines.Any(l => l.PurchaseOrderLineId == purchaseOrderLineId))
        {
            throw new DomainException("receipt.duplicate-line", "This PO line is already on the receipt.");
        }
        var line = new GoodsReceiptLine(Id, purchaseOrderLineId, productId, receivedUnitId, factorToBase,
            receivedQty, acceptedQty, damagedQty, missingQty, discrepancyNote);
        _lines.Add(line);
        return line;
    }

    public void SetNotes(string? notes)
    {
        EnsureDraft();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    /// <summary>Confirms the receipt; the caller posts Receipt movements and updates the PO.</summary>
    public void Post(string number)
    {
        EnsureDraft();
        if (_lines.Count == 0)
        {
            throw new DomainException("receipt.no-lines", "Add at least one line.");
        }
        Number = Stock.Number(number, "receipt.number");
        Status = GoodsReceiptStatus.Posted;
        Raise(new BusinessEventOccurred("GoodsReceived", nameof(GoodsReceipt), Id, ReceivedAt,
            new Dictionary<string, object?> { ["number"] = Number, ["purchaseOrderId"] = PurchaseOrderId }));
    }

    public void Cancel()
    {
        EnsureDraft();
        Status = GoodsReceiptStatus.Cancelled;
    }

    private void EnsureDraft()
    {
        if (Status != GoodsReceiptStatus.Draft)
        {
            throw new DomainException("receipt.locked", "Only draft receipts can be changed.");
        }
    }
}

public sealed class GoodsReceiptLine : AuditableTenantEntity
{
    private GoodsReceiptLine() { }

    internal GoodsReceiptLine(Guid goodsReceiptId, Guid purchaseOrderLineId, Guid? productId, Guid receivedUnitId, decimal factorToBase,
        decimal receivedQty, decimal acceptedQty, decimal damagedQty, decimal missingQty, string? discrepancyNote)
    {
        if (receivedQty < 0 || acceptedQty < 0 || damagedQty < 0 || missingQty < 0)
        {
            throw new DomainException("receipt-line.qty", "Quantities cannot be negative.");
        }
        if (acceptedQty + damagedQty != receivedQty)
        {
            throw new DomainException("receipt-line.balance", "Accepted plus damaged must equal received.");
        }
        if ((damagedQty > 0 || missingQty > 0) && string.IsNullOrWhiteSpace(discrepancyNote))
        {
            throw new DomainException("receipt-line.note", "Explain damaged or missing goods in the discrepancy note.");
        }
        GoodsReceiptId = goodsReceiptId;
        PurchaseOrderLineId = purchaseOrderLineId;
        ProductId = productId;
        ReceivedUnitId = receivedUnitId;
        ReceivedQty = Stock.Round(receivedQty);
        AcceptedQty = Stock.Round(acceptedQty);
        DamagedQty = Stock.Round(damagedQty);
        MissingQty = Stock.Round(missingQty);
        AcceptedBaseQty = Quantity.FromEntered(acceptedQty, factorToBase).Value;
        DiscrepancyNote = string.IsNullOrWhiteSpace(discrepancyNote) ? null : discrepancyNote.Trim();
    }

    public Guid GoodsReceiptId { get; private set; }
    public Guid PurchaseOrderLineId { get; private set; }
    public Guid? ProductId { get; private set; }
    public Guid ReceivedUnitId { get; private set; }
    public decimal ReceivedQty { get; private set; }
    public decimal AcceptedQty { get; private set; }
    public decimal DamagedQty { get; private set; }
    public decimal MissingQty { get; private set; }

    /// <summary>What goes to stock, in base units.</summary>
    public decimal AcceptedBaseQty { get; private set; }

    public string? DiscrepancyNote { get; private set; }
}

// ---------------------------------------------------------------- Reorder suggestions

/// <summary>Raised when available stock falls below the product's minimum. A person turns it into a request; never an automatic purchase.</summary>
public sealed class ReorderSuggestion : AuditableTenantEntity
{
    private ReorderSuggestion() { }

    public ReorderSuggestion(Guid productId, Guid warehouseId, decimal suggestedBaseQty, Guid? preferredSupplierId)
    {
        Stock.Positive(suggestedBaseQty, "reorder.qty");
        ProductId = productId;
        WarehouseId = warehouseId;
        SuggestedBaseQty = Stock.Round(suggestedBaseQty);
        PreferredSupplierId = preferredSupplierId;
        Status = ReorderSuggestionStatus.Open;
    }

    public Guid ProductId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public decimal SuggestedBaseQty { get; private set; }
    public Guid? PreferredSupplierId { get; private set; }
    public ReorderSuggestionStatus Status { get; private set; }
    public Guid? ConvertedRequestId { get; private set; }

    public void ConvertTo(Guid requestId)
    {
        EnsureOpen();
        ConvertedRequestId = requestId;
        Status = ReorderSuggestionStatus.Converted;
    }

    public void Dismiss()
    {
        EnsureOpen();
        Status = ReorderSuggestionStatus.Dismissed;
    }

    private void EnsureOpen()
    {
        if (Status != ReorderSuggestionStatus.Open)
        {
            throw new DomainException("reorder.closed", "This suggestion is already handled.");
        }
    }
}
