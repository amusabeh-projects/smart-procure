using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;

namespace SmartProcure.Domain.Entities
{
    /// <summary>One stock movement (positive in, negative out). Append-only: corrections are new movements.</summary>
    public class StockTransaction : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int WarehouseId { get; set; }
        public int ProductId { get; set; }
        public int TransactionTypeId { get; set; }
        public decimal Quantity { get; set; }
        public decimal BalanceAfter { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string? Notes { get; set; }
        public Warehouse? Warehouse { get; set; }
        public Product? Product { get; set; }
        public TransactionType? TransactionType { get; set; }
        public User? User { get; set; }
    }
}
