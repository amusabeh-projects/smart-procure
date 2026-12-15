using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;

namespace SmartProcure.Domain.Entities
{
    public class PurchaseRequest : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Number { get; set; } = string.Empty;
        public int RequesterId { get; set; }
        public int BranchId { get; set; }
        public int? DepartmentId { get; set; }
        public int PriorityId { get; set; }
        public int StatusId { get; set; }
        public DateTime? RequiredDate { get; set; }
        public string? Justification { get; set; }
        public int? ApprovedById { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? StatusReason { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public User? Requester { get; set; }
        public User? ApprovedBy { get; set; }
        public Branch? Branch { get; set; }
        public Department? Department { get; set; }
        public RequestPriority? Priority { get; set; }
        public RequestStatus? Status { get; set; }
        public ICollection<PurchaseRequestLine> Lines { get; set; } = new List<PurchaseRequestLine>();
        public ICollection<PurchaseRequestAttachment> Attachments { get; set; } = new List<PurchaseRequestAttachment>();
    }
}
