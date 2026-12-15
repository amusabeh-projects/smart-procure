namespace SmartProcure.Domain.DTOs.Common
{
    public class PagedResponseDTO<T>
    {
        public int Count { get; set; }
        public required List<T> Records { get; set; }
    }
}
