using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.FileDTOs;
using Microsoft.AspNetCore.Http;

namespace SmartProcure.Application.Interfaces.Files
{
    public interface IFileStorageService
    {
        Task<Response<FileUploadResponseDTO>> UploadFileAsync(IFormFile file, string? filePath = "");
        Task<Response<DownloadFileDTO>> Download(string fileName, string? folderName = "");
        Task<Response<string>> DeleteFileAsync(string fileName, string? folder = "");
    }
}
