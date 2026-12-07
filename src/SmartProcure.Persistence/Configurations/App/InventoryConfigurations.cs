using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Suppliers;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

// Phase 2 spec, section 4.7 (inventory schema). Quantities decimal(18,4) in base units,
// average cost decimal(19,6), values decimal(19,4).

internal static class InventoryNumbers
{
    /// <summary>Unique per tenant once assigned; drafts have no number yet.</summary>
    public static void HasDocumentNumber<T>(this EntityTypeBuilder<T> b, string table) where T : class
    {
        b.Property<string?>("Number").HasMaxLength(40).IsUnicode(false);
        b.HasIndex("TenantId", "Number").IsUnique().HasFilter("[Number] IS NOT NULL").HasDatabaseName($"UX_{table}_TenantId_Number");
    }
}

internal sealed class InventoryBalanceConfig : IEntityTypeConfiguration<InventoryBalance>
{
    public void Configure(EntityTypeBuilder<InventoryBalance> b)
    {
        b.ToTable("InventoryBalances", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.OnHandQty).HasPrecision(18, 4);
        b.Property(x => x.ReservedQty).HasPrecision(18, 4);
        b.Property(x => x.AvailableQty).HasPrecision(18, 4).HasComputedColumnSql("[OnHandQty] - [ReservedQty]", stored: true);
        b.Property(x => x.AverageUnitCostBase).HasPrecision(19, 6);

        b.HasIndex(x => new { x.TenantId, x.ProductId, x.WarehouseId, x.LocationId, x.LotId }).IsUnique()
            .HasDatabaseName("UX_InventoryBalances_TenantId_Product_Warehouse_Location_Lot");
        b.HasIndex(x => new { x.TenantId, x.WarehouseId }).IncludeProperties(x => new { x.OnHandQty, x.AvailableQty })
            .HasDatabaseName("IX_InventoryBalances_TenantId_WarehouseId");

        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.NoAction);

        // Negative on-hand is refused by the posting service unless the organization allows it,
        // so the database only guards the reservation side.
        b.ToTable(t => t.HasCheckConstraint("CK_InventoryBalances_Reserved", "[ReservedQty] >= 0"));
    }
}

internal sealed class InventoryTransactionConfig : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> b)
    {
        b.ToTable("InventoryTransactions", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.QtyBase).HasPrecision(18, 4);
        b.Property(x => x.BalanceAfterQty).HasPrecision(18, 4);
        b.Property(x => x.UnitCostBase).HasPrecision(19, 6);
        b.Property(x => x.ValueBase).HasPrecision(19, 4);

        // Idempotent posting: one movement of each type per source line. A retried post finds it and stops.
        b.HasIndex(x => new { x.TenantId, x.SourceType, x.SourceLineId, x.Type }).IsUnique()
            .HasDatabaseName("UX_InventoryTransactions_TenantId_Source_Type");
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.WarehouseId, x.PostedAt })
            .HasDatabaseName("IX_InventoryTransactions_TenantId_Product_Warehouse_PostedAt");

        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.NoAction);

        b.HasEnumCheck<InventoryTransaction, InventoryTransactionType>("InventoryTransactions", nameof(InventoryTransaction.Type));
        b.HasEnumCheck<InventoryTransaction, InventorySourceType>("InventoryTransactions", nameof(InventoryTransaction.SourceType));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_InventoryTransactions_Sign",
                "[QtyBase] <> 0 AND ([Type] NOT IN (1, 4) OR [QtyBase] > 0) AND ([Type] NOT IN (2, 3) OR [QtyBase] < 0)");
            t.HasCheckConstraint("CK_InventoryTransactions_UnitCost", "[UnitCostBase] >= 0");
        });
    }
}

internal sealed class StockTransferConfig : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> b)
    {
        b.ToTable("StockTransfers", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasDocumentNumber("StockTransfers");
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.FromWarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.ToWarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.TransferId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasEnumCheck<StockTransfer, TransferStatus>("StockTransfers", nameof(StockTransfer.Status));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_StockTransfers_Warehouses", "[FromWarehouseId] <> [ToWarehouseId]");
            t.HasCheckConstraint("CK_StockTransfers_Number", "[Status] IN (1, 4) OR [Number] IS NOT NULL");
        });
    }
}

internal sealed class StockTransferLineConfig : IEntityTypeConfiguration<StockTransferLine>
{
    public void Configure(EntityTypeBuilder<StockTransferLine> b)
    {
        b.ToTable("StockTransferLines", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Qty).HasPrecision(18, 4);
        b.Property(x => x.ReceivedQty).HasPrecision(18, 4);
        b.HasIndex(x => new { x.TenantId, x.TransferId, x.LineNo }).IsUnique().HasDatabaseName("UX_StockTransferLines_TenantId_TransferId_LineNo");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_StockTransferLines_Qty", "[Qty] > 0 AND [ReceivedQty] BETWEEN 0 AND [Qty]"));
    }
}

internal sealed class StockAdjustmentConfig : IEntityTypeConfiguration<StockAdjustment>
{
    public void Configure(EntityTypeBuilder<StockAdjustment> b)
    {
        b.ToTable("StockAdjustments", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasDocumentNumber("StockAdjustments");
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.AdjustmentId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasEnumCheck<StockAdjustment, AdjustmentReason>("StockAdjustments", nameof(StockAdjustment.Reason));
        b.HasEnumCheck<StockAdjustment, AdjustmentStatus>("StockAdjustments", nameof(StockAdjustment.Status));
        b.ToTable(t => t.HasCheckConstraint("CK_StockAdjustments_Number", "[Status] = 1 OR [Number] IS NOT NULL"));
    }
}

internal sealed class StockAdjustmentLineConfig : IEntityTypeConfiguration<StockAdjustmentLine>
{
    public void Configure(EntityTypeBuilder<StockAdjustmentLine> b)
    {
        b.ToTable("StockAdjustmentLines", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.QtyDelta).HasPrecision(18, 4);
        b.Property(x => x.UnitCostBase).HasPrecision(19, 6);
        b.HasIndex(x => new { x.TenantId, x.AdjustmentId, x.LineNo }).IsUnique().HasDatabaseName("UX_StockAdjustmentLines_TenantId_AdjustmentId_LineNo");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_StockAdjustmentLines_Qty", "[QtyDelta] <> 0 AND ([UnitCostBase] IS NULL OR ([UnitCostBase] >= 0 AND [QtyDelta] > 0))"));
    }
}

internal sealed class StockCountConfig : IEntityTypeConfiguration<StockCount>
{
    public void Configure(EntityTypeBuilder<StockCount> b)
    {
        b.ToTable("StockCounts", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Number).HasMaxLength(40).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasDatabaseName("UX_StockCounts_TenantId_Number");
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.CountId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasEnumCheck<StockCount, CountStatus>("StockCounts", nameof(StockCount.Status));
    }
}

internal sealed class StockCountLineConfig : IEntityTypeConfiguration<StockCountLine>
{
    public void Configure(EntityTypeBuilder<StockCountLine> b)
    {
        b.ToTable("StockCountLines", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SystemQty).HasPrecision(18, 4);
        b.Property(x => x.CountedQty).HasPrecision(18, 4);
        b.Property(x => x.VarianceQty).HasPrecision(18, 4).HasComputedColumnSql("[CountedQty] - [SystemQty]", stored: true);
        b.HasIndex(x => new { x.TenantId, x.CountId, x.ProductId, x.LocationId }).IsUnique()
            .HasDatabaseName("UX_StockCountLines_TenantId_CountId_ProductId_LocationId");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_StockCountLines_Counted", "[CountedQty] IS NULL OR [CountedQty] >= 0"));
    }
}

internal sealed class StockReservationConfig : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> b)
    {
        b.ToTable("StockReservations", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Qty).HasPrecision(18, 4);
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.WarehouseId, x.Status }).HasDatabaseName("IX_StockReservations_TenantId_Product_Warehouse_Status");
        b.HasIndex(x => new { x.TenantId, x.SourceType, x.SourceLineId }).HasDatabaseName("IX_StockReservations_TenantId_Source");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<StockReservation, ReservationStatus>("StockReservations", nameof(StockReservation.Status));
        b.HasEnumCheck<StockReservation, InventorySourceType>("StockReservations", nameof(StockReservation.SourceType));
        b.ToTable(t => t.HasCheckConstraint("CK_StockReservations_Qty", "[Qty] > 0"));
    }
}

internal sealed class GoodsReceiptConfig : IEntityTypeConfiguration<GoodsReceipt>
{
    public void Configure(EntityTypeBuilder<GoodsReceipt> b)
    {
        b.ToTable("GoodsReceipts", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasDocumentNumber("GoodsReceipts");
        b.Property(x => x.DeliveryNoteNo).HasMaxLength(60);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => new { x.TenantId, x.PurchaseOrderId }).HasDatabaseName("IX_GoodsReceipts_TenantId_PurchaseOrderId");
        b.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.GoodsReceiptId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasEnumCheck<GoodsReceipt, GoodsReceiptStatus>("GoodsReceipts", nameof(GoodsReceipt.Status));
        b.ToTable(t => t.HasCheckConstraint("CK_GoodsReceipts_Number", "[Status] IN (1, 3) OR [Number] IS NOT NULL"));
    }
}

internal sealed class GoodsReceiptLineConfig : IEntityTypeConfiguration<GoodsReceiptLine>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLine> b)
    {
        b.ToTable("GoodsReceiptLines", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        foreach (var qty in new[] { nameof(GoodsReceiptLine.ReceivedQty), nameof(GoodsReceiptLine.AcceptedQty), nameof(GoodsReceiptLine.DamagedQty),
                     nameof(GoodsReceiptLine.MissingQty), nameof(GoodsReceiptLine.AcceptedBaseQty) })
        {
            b.Property<decimal>(qty).HasPrecision(18, 4);
        }
        b.Property(x => x.DiscrepancyNote).HasMaxLength(1000);
        b.HasIndex(x => new { x.TenantId, x.GoodsReceiptId, x.PurchaseOrderLineId }).IsUnique()
            .HasDatabaseName("UX_GoodsReceiptLines_TenantId_GoodsReceiptId_PurchaseOrderLineId");
        b.HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => x.PurchaseOrderLineId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.ReceivedUnitId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_GoodsReceiptLines_Balance", "[AcceptedQty] + [DamagedQty] = [ReceivedQty]");
            t.HasCheckConstraint("CK_GoodsReceiptLines_NonNegative",
                "[ReceivedQty] >= 0 AND [AcceptedQty] >= 0 AND [DamagedQty] >= 0 AND [MissingQty] >= 0 AND [AcceptedBaseQty] >= 0");
        });
    }
}

internal sealed class ReorderSuggestionConfig : IEntityTypeConfiguration<ReorderSuggestion>
{
    public void Configure(EntityTypeBuilder<ReorderSuggestion> b)
    {
        b.ToTable("ReorderSuggestions", Schemas.Inventory);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SuggestedBaseQty).HasPrecision(18, 4);
        // One open suggestion per product and warehouse; the low-stock job updates it instead of adding more.
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.WarehouseId }).IsUnique().HasFilter("[Status] = 1")
            .HasDatabaseName("UX_ReorderSuggestions_TenantId_Product_Warehouse_Open");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Supplier>().WithMany().HasForeignKey(x => x.PreferredSupplierId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Request>().WithMany().HasForeignKey(x => x.ConvertedRequestId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<ReorderSuggestion, ReorderSuggestionStatus>("ReorderSuggestions", nameof(ReorderSuggestion.Status));
        b.ToTable(t => t.HasCheckConstraint("CK_ReorderSuggestions_Converted", "[Status] <> 2 OR [ConvertedRequestId] IS NOT NULL"));
    }
}
