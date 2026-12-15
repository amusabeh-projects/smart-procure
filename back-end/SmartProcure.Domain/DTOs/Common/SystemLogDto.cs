namespace SmartProcure.Domain.DTOs.Common
{
    public class SystemLogDto
    {
        public required string Exception { get; set; }
        public string? StackTrace { get; set; }

        public string? Method { get; set; }

        override
        public string ToString()
        {
            return $"Exception : {Exception} \nStackTrace{StackTrace}";

        }
    }
}
