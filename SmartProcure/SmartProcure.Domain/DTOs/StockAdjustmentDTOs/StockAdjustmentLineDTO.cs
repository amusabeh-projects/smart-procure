namespace SmartProcure.Domain.DTOs.StockAdjustmentDTOs
{
    public class StockAdjustmentLineDTO
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public decimal QuantityChange { get; set; }
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
    }
}
