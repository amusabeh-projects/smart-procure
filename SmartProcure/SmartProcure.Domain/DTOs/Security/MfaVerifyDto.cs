namespace SmartProcure.Domain.DTOs.Security
{
    public class MfaVerifyDto
    {
        public required string MfaToken { get; set; }
        public required string Code { get; set; }
    }
}
