namespace SmartProcure.Domain.DTOs.ProductDTOs
{
    public class ProductDTO
    {
        public int Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? Description { get; set; }
        public string? Barcode { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int UnitOfMeasureId { get; set; }
        public string? UnitOfMeasureName { get; set; }
        public decimal MinimumStock { get; set; }
        public decimal ReorderQuantity { get; set; }
        public decimal LastPurchasePrice { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }
}
