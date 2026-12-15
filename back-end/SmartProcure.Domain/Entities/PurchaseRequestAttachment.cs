using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class PurchaseRequestAttachment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int PurchaseRequestId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public PurchaseRequest? PurchaseRequest { get; set; }
    }
}
