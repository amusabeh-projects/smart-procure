namespace SmartProcure.Domain.DTOs.Security
{
    public class LoginDto
    {
        public required string Email { set; get; }
        public required string Password { set; get; }
    }
}
