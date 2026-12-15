using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class Supplier : BaseEntity, ITenantEntity, ISoftDelete
    {
        public int TenantId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? TaxNumber { get; set; }
        public string? Address { get; set; }
        public int? CountryId { get; set; }
        public int? PaymentTermId { get; set; }
        public int StatusId { get; set; }
        public string? Notes { get; set; }
        public Lookup.Country? Country { get; set; }
        public Lookup.PaymentTerm? PaymentTerm { get; set; }
        public Lookup.SupplierStatus? Status { get; set; }
        public bool IsDeleted { get; set; }
        public int? DeletedBy { get; set; }
        public DateTimeOffset? DeletedDate { get; set; }
    }
}
