using Microsoft.AspNetCore.Http;

namespace SmartProcure.Domain.DTOs.FileDTOs
{
    public class FileUploadRequest
    {
        public IFormFile File { get; set; }
    }
}
