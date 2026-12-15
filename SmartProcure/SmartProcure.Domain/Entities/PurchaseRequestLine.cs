using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class PurchaseRequestLine : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int PurchaseRequestId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal EstimatedUnitPrice { get; set; }
        public string? Notes { get; set; }
        public PurchaseRequest? PurchaseRequest { get; set; }
        public Product? Product { get; set; }
    }
}
