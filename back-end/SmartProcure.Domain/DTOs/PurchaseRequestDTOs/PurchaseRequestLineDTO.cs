namespace SmartProcure.Domain.DTOs.PurchaseRequestDTOs
{
    public class PurchaseRequestLineDTO
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal EstimatedUnitPrice { get; set; }
        public string? Notes { get; set; }
        public string? ProductName { get; set; }
        public string? ProductSku { get; set; }
    }
}
