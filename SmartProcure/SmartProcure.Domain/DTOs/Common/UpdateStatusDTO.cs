namespace SmartProcure.Domain.DTOs.Common
{
    public class UpdateStatusDTO
    {
        public int Id { get; set; }
        public int StatusId { get; set; }
        public string? Reason { get; set; }
    }
}
