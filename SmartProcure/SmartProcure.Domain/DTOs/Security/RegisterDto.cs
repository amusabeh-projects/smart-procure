namespace SmartProcure.Domain.DTOs.Security
{
    public class RegisterDto
    {
        public required string FullName { get; set; }
        public required string Email { get; set; }
        public required string Password { get; set; }
        public required string OrganizationName { get; set; }
        public required string Slug { get; set; }
        public int CountryId { get; set; }
        public int IndustryId { get; set; }
        public string PreferredLanguage { get; set; } = "en";
    }
}
