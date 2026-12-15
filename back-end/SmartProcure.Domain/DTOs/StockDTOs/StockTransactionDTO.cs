namespace SmartProcure.Domain.DTOs.StockDTOs
{
    public class StockTransactionDTO
    {
        public int Id { get; set; }
        public int WarehouseId { get; set; }
        public int ProductId { get; set; }
        public int TransactionTypeId { get; set; }
        public decimal Quantity { get; set; }
        public decimal BalanceAfter { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? WarehouseName { get; set; }
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
        public string? TransactionTypeName { get; set; }
        public string? UserName { get; set; }
    }
}
