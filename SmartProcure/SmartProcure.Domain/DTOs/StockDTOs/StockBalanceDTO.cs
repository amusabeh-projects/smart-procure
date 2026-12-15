namespace SmartProcure.Domain.DTOs.StockDTOs
{
    public class StockBalanceDTO
    {
        public int Id { get; set; }
        public int WarehouseId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public string? WarehouseName { get; set; }
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
        public string? UnitOfMeasureName { get; set; }
        public decimal MinimumStock { get; set; }
        public bool IsLowStock { get; set; }
    }
}
