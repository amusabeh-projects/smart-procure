using Microsoft.AspNetCore.Http;
using SmartProcure.Domain.DTOs.AttachmentDTOs;

namespace SmartProcure.Domain.DTOs.PurchaseRequestDTOs
{
    public class PurchaseRequestDTO
    {
        public int Id { get; set; }
        public string? Number { get; set; }
        public int RequesterId { get; set; }
        public int BranchId { get; set; }
        public int? DepartmentId { get; set; }
        public int PriorityId { get; set; }
        public int StatusId { get; set; }
        public DateTime? RequiredDate { get; set; }
        public string? Justification { get; set; }
        public string? StatusReason { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? RequesterName { get; set; }
        public string? ApprovedByName { get; set; }
        public string? BranchName { get; set; }
        public string? DepartmentName { get; set; }
        public string? PriorityName { get; set; }
        public string? StatusName { get; set; }
        public decimal EstimatedTotal { get; set; }
        /// <summary>Sent as JSON text in the multipart form (lines and files travel together).</summary>
        public string? LinesJson { get; set; }
        public List<PurchaseRequestLineDTO> Lines { get; set; } = new();
        public List<IFormFile>? Files { get; set; }
        public List<PurchaseRequestAttachmentDTO>? SavedAttachments { get; set; }
        public List<int>? DeletedAttachmentIds { get; set; } = new List<int>();
    }
}
