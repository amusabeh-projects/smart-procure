namespace SmartProcure.Domain.DTOs.OrganizationDTOs
{
    public class OrganizationDTO
    {
        public int Id { get; set; }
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
        public string? CountryName { get; set; }
        public string? CurrencyName { get; set; }
        public string? CurrencyCode { get; set; }
        public string? IndustryName { get; set; }
        public string? StatusName { get; set; }
        public string? SubscriptionPlanName { get; set; }
        public int MaxUsers { get; set; }
        public int MaxBranches { get; set; }
        public int MaxWarehouses { get; set; }
        public int UsersCount { get; set; }
        public int BranchesCount { get; set; }
        public int WarehousesCount { get; set; }
    }
}
