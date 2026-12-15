using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;

namespace SmartProcure.Domain.Entities
{
    public class User : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public int RoleId { get; set; }
        public int StatusId { get; set; }
        public int? BranchId { get; set; }
        public int? DepartmentId { get; set; }
        public string PreferredLanguage { get; set; } = "en";
        public bool MfaEnabled { get; set; }
        public string? MfaSecret { get; set; }
        public long? MfaLastTimeStep { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public Tenant? Tenant { get; set; }
        public Role? Role { get; set; }
        public UserStatus? Status { get; set; }
        public Branch? Branch { get; set; }
        public Department? Department { get; set; }
    }
}
