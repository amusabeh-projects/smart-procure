namespace SmartProcure.Domain.DTOs.GoodsReceiptDTOs
{
    public class GoodsReceiptLineDTO
    {
        public int Id { get; set; }
        public int PurchaseOrderLineId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
    }
}
