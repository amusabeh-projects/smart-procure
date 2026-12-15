using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;

namespace SmartProcure.Domain.Entities
{
    /// <summary>An organization using SmartProcure. Every tenant-owned row carries its Id.</summary>
    public class Tenant : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string? LegalName { get; set; }
        public string? TaxNumber { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public int CountryId { get; set; }
        public int CurrencyId { get; set; }
        public int IndustryId { get; set; }
        public string TimeZone { get; set; } = "Asia/Riyadh";
        public string DefaultLanguage { get; set; } = "en";
        public int StatusId { get; set; }
        public int SubscriptionPlanId { get; set; }
        public DateTime? TrialEndsAt { get; set; }
        public bool IsSetupCompleted { get; set; }
        public Country? Country { get; set; }
        public Currency? Currency { get; set; }
        public Industry? Industry { get; set; }
        public TenantStatus? Status { get; set; }
        public SubscriptionPlan? SubscriptionPlan { get; set; }
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
