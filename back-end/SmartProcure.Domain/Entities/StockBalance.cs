using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    /// <summary>Quantity on hand of one product in one warehouse. Changed only by StockService.Post.</summary>
    public class StockBalance : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int WarehouseId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        /// <summary>Concurrency token: two receipts posting to the same balance at once cannot both win silently.</summary>
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public Warehouse? Warehouse { get; set; }
        public Product? Product { get; set; }
    }
}
