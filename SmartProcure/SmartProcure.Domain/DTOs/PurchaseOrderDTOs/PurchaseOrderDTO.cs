namespace SmartProcure.Domain.DTOs.PurchaseOrderDTOs
{
    public class PurchaseOrderDTO
    {
        public int Id { get; set; }
        public string? Number { get; set; }
        public int SupplierId { get; set; }
        public int? PurchaseRequestId { get; set; }
        public int BranchId { get; set; }
        public int WarehouseId { get; set; }
        public int StatusId { get; set; }
        public int CurrencyId { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? ExpectedDate { get; set; }
        public string? Notes { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime? IssuedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? SupplierName { get; set; }
        public string? PurchaseRequestNumber { get; set; }
        public string? BranchName { get; set; }
        public string? WarehouseName { get; set; }
        public string? StatusName { get; set; }
        public string? CurrencyCode { get; set; }
        public string? CreatedByName { get; set; }
        public List<PurchaseOrderLineDTO> Lines { get; set; } = new();
    }
}
