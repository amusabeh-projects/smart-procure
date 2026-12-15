namespace SmartProcure.Domain.DTOs.StockAdjustmentDTOs
{
    public class StockAdjustmentDTO
    {
        public int Id { get; set; }
        public string? Number { get; set; }
        public int WarehouseId { get; set; }
        public int ReasonId { get; set; }
        public DateTime AdjustedAt { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? WarehouseName { get; set; }
        public string? ReasonName { get; set; }
        public string? AdjustedByName { get; set; }
        public List<StockAdjustmentLineDTO> Lines { get; set; } = new();
    }
}
