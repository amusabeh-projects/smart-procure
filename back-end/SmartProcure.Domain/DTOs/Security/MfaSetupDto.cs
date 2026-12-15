namespace SmartProcure.Domain.DTOs.Security
{
    public class MfaSetupDto
    {
        public string Secret { get; set; } = string.Empty;
        public string OtpAuthUri { get; set; } = string.Empty;
    }
}
