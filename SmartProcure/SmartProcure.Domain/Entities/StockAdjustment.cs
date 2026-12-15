using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;

namespace SmartProcure.Domain.Entities
{
    public class StockAdjustment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Number { get; set; } = string.Empty;
        public int WarehouseId { get; set; }
        public int ReasonId { get; set; }
        public int AdjustedById { get; set; }
        public DateTime AdjustedAt { get; set; }
        public string? Notes { get; set; }
        public Warehouse? Warehouse { get; set; }
        public AdjustmentReason? Reason { get; set; }
        public User? AdjustedBy { get; set; }
        public ICollection<StockAdjustmentLine> Lines { get; set; } = new List<StockAdjustmentLine>();
    }
}
