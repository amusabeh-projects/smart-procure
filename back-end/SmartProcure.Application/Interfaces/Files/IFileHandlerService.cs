using SmartProcure.Domain.DTOs.FileDTOs;
using Microsoft.AspNetCore.Http;

namespace SmartProcure.Application.Interfaces.Files
{
    public interface IFileHandlerService
    {
        Task<(bool Success, List<T> Items)> AddFilesAsync<T>(List<IFormFile> files, Func<FileUploadResponseDTO, T> factory, string? folder = "");
        Task<bool> DeleteFilesAsync(List<string> paths, string? folder = "");
    }
}
