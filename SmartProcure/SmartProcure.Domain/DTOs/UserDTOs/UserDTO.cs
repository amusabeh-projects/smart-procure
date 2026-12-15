namespace SmartProcure.Domain.DTOs.UserDTOs
{
    public class UserDTO
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        /// <summary>Only on create: the first password, emailed to the person.</summary>
        public string? Password { get; set; }
        public string? Phone { get; set; }
        public int RoleId { get; set; }
        public int StatusId { get; set; }
        public int? BranchId { get; set; }
        public int? DepartmentId { get; set; }
        public string PreferredLanguage { get; set; } = "en";
        public bool MfaEnabled { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? RoleName { get; set; }
        public string? StatusName { get; set; }
        public string? BranchName { get; set; }
        public string? DepartmentName { get; set; }
    }
}
