using SmartProcure.Domain.Inventory;

namespace SmartProcure.Application.Abstractions;

/// <summary>
/// One stock movement to post. Quantity is signed and in base units. UnitCostBase is only used for
/// incoming movements (receipts, found stock); outgoing ones are valued at the current average cost.
/// </summary>
public sealed record StockMovement(
    Guid ProductId,
    Guid WarehouseId,
    Guid? LocationId,
    InventoryTransactionType Type,
    decimal QtyBase,
    decimal? UnitCostBase,
    InventorySourceType SourceType,
    Guid SourceId,
    Guid SourceLineId);

/// <param name="Posted">Movements written by this call.</param>
/// <param name="AlreadyPosted">Movements skipped because the same source line and type was posted before (a retry).</param>
public sealed record PostingResult(int Posted, int AlreadyPosted);

/// <summary>
/// The only writer of stock (Phase 2 spec 5.3). Each call is one database transaction: lock the
/// affected balance rows in a fixed order, check stock, write the movements with the balance after
/// them, update the weighted average cost, and update the documents they came from.
/// Posting is idempotent: a movement for a source line and type that already exists is skipped.
/// Call it on a context with no pending changes; it saves only its own work.
/// </summary>
public interface IInventoryPostingService
{
    Task<PostingResult> PostAsync(IReadOnlyList<StockMovement> movements, CancellationToken ct = default);

    /// <summary>
    /// Posts a draft goods receipt: accepted goods go to stock at the order's net unit price in the
    /// base currency, the order lines record the receipt, and linked request lines are fulfilled.
    /// Posting an already posted receipt does nothing.
    /// </summary>
    Task<PostingResult> PostGoodsReceiptAsync(Guid goodsReceiptId, string number, CancellationToken ct = default);
}
