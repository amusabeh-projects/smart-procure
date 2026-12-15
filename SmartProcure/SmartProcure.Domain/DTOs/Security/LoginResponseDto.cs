namespace SmartProcure.Domain.DTOs.Security
{
    public class LoginResponseDto
    {
        public string? Token { get; set; }
        public int ExpireDurationInMinutes { get; set; }
        public int RoleId { get; set; }
        public int TenantId { get; set; }
        public bool IsSetupCompleted { get; set; }
        public string PreferredLanguage { get; set; } = "en";
        /// <summary>Owners use two-step sign-in: when set, <see cref="MfaToken"/> must be completed first.</summary>
        public bool RequiresMfa { get; set; }
        public bool RequiresMfaSetup { get; set; }
        public string? MfaToken { get; set; }
    }
}
