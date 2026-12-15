using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class UnitOfMeasure : BaseEntity, ITenantEntity, ISoftDelete
    {
        public int TenantId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public bool IsActive { get; set; } = true;

        public bool IsDeleted { get; set; }
        public int? DeletedBy { get; set; }
        public DateTimeOffset? DeletedDate { get; set; }
    }
}
