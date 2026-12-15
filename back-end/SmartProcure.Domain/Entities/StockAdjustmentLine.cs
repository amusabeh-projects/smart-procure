using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class StockAdjustmentLine : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int StockAdjustmentId { get; set; }
        public int ProductId { get; set; }
        /// <summary>Positive adds stock, negative removes it.</summary>
        public decimal QuantityChange { get; set; }
        public StockAdjustment? StockAdjustment { get; set; }
        public Product? Product { get; set; }
    }
}
