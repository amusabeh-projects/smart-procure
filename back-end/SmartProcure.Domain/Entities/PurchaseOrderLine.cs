using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class PurchaseOrderLine : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int PurchaseOrderId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
        public Product? Product { get; set; }
    }
}
