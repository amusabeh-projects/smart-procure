using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    /// <summary>Receiving goods against a purchase order. Saving it adds stock; receipts are never edited or deleted.</summary>
    public class GoodsReceipt : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Number { get; set; } = string.Empty;
        public int PurchaseOrderId { get; set; }
        public int WarehouseId { get; set; }
        public int ReceivedById { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string? Notes { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
        public Warehouse? Warehouse { get; set; }
        public User? ReceivedBy { get; set; }
        public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
    }
}
