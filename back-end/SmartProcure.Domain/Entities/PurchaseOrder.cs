using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;

namespace SmartProcure.Domain.Entities
{
    public class PurchaseOrder : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Number { get; set; } = string.Empty;
        public int SupplierId { get; set; }
        public int? PurchaseRequestId { get; set; }
        public int BranchId { get; set; }
        public int WarehouseId { get; set; }
        public int StatusId { get; set; }
        public int CurrencyId { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? ExpectedDate { get; set; }
        public string? Notes { get; set; }
        public decimal TotalAmount { get; set; }
        public int CreatedById { get; set; }
        public DateTime? IssuedAt { get; set; }
        public Supplier? Supplier { get; set; }
        public PurchaseRequest? PurchaseRequest { get; set; }
        public Branch? Branch { get; set; }
        public Warehouse? Warehouse { get; set; }
        public PurchaseOrderStatus? Status { get; set; }
        public Currency? Currency { get; set; }
        public User? CreatedBy { get; set; }
        public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
    }
}
