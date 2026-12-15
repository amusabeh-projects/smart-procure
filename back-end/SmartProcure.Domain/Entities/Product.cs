using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class Product : BaseEntity, ITenantEntity, ISoftDelete
    {
        public int TenantId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? Description { get; set; }
        public string? Barcode { get; set; }
        public int CategoryId { get; set; }
        public int UnitOfMeasureId { get; set; }
        public decimal MinimumStock { get; set; }
        public decimal ReorderQuantity { get; set; }
        public decimal LastPurchasePrice { get; set; }
        public bool IsActive { get; set; } = true;
        public ProductCategory? Category { get; set; }
        public UnitOfMeasure? UnitOfMeasure { get; set; }
        public bool IsDeleted { get; set; }
        public int? DeletedBy { get; set; }
        public DateTimeOffset? DeletedDate { get; set; }
    }
}
