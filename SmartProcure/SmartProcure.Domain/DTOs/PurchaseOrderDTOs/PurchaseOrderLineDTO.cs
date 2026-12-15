namespace SmartProcure.Domain.DTOs.PurchaseOrderDTOs
{
    public class PurchaseOrderLineDTO
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public decimal LineTotal { get; set; }
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
    }
}
