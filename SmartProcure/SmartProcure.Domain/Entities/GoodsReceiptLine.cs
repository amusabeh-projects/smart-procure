using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class GoodsReceiptLine : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int GoodsReceiptId { get; set; }
        public int PurchaseOrderLineId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public GoodsReceipt? GoodsReceipt { get; set; }
        public PurchaseOrderLine? PurchaseOrderLine { get; set; }
        public Product? Product { get; set; }
    }
}
