
namespace SmartProcure.Domain.DTOs.Common
{
    public class ExceptionLogDto : SystemLogDto
    {
        public DateTime ExceptionDate { get; set; }
        public required string RequestUrl { get; set; }
        public required string RequestBody { get; set; }
    }
}
