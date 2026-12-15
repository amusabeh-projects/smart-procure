namespace SmartProcure.Shared.Models
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; }
        public int Port { get; set; }
        public string From { get; set; }
        public bool EnableSsl { get; set; }
        public string ManagerEmail { get; set; }
        
    }
}
