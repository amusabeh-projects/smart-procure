namespace SmartProcure.Domain.DTOs.UserDTOs
{
    public class ProfileDTO
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string PreferredLanguage { get; set; } = "en";
        public int RoleId { get; set; }
        public string? RoleName { get; set; }
        public bool MfaEnabled { get; set; }
        public string? OrganizationName { get; set; }
    }
}
