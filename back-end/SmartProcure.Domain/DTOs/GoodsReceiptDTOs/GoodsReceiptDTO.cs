namespace SmartProcure.Domain.DTOs.GoodsReceiptDTOs
{
    public class GoodsReceiptDTO
    {
        public int Id { get; set; }
        public string? Number { get; set; }
        public int PurchaseOrderId { get; set; }
        public int WarehouseId { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? PurchaseOrderNumber { get; set; }
        public string? SupplierName { get; set; }
        public string? WarehouseName { get; set; }
        public string? ReceivedByName { get; set; }
        public List<GoodsReceiptLineDTO> Lines { get; set; } = new();
    }
}
