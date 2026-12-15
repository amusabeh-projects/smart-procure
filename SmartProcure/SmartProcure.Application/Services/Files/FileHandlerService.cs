using SmartProcure.Application.Interfaces.Files;
using SmartProcure.Domain.DTOs.FileDTOs;
using Microsoft.AspNetCore.Http;

namespace SmartProcure.Application.Services.Files
{
    public class FileHandlerService : IFileHandlerService
    {
        private readonly IFileStorageService _fileStorageService;

        public FileHandlerService(IFileStorageService fileStorageService)
        {
            _fileStorageService = fileStorageService;
        }

        public async Task<(bool Success, List<T> Items)> AddFilesAsync<T>(
        List<IFormFile> files,
        Func<FileUploadResponseDTO, T> factory,
        string? folder = "")
        {
            if (files == null || !files.Any())
                return (true, new List<T>());

            var items = new List<T>();
            var uploadedFiles = new List<string>();

            foreach (var file in files)
            {
                var uploadResult = await _fileStorageService.UploadFileAsync(file, folder);

                if (!uploadResult.Success || uploadResult.Result == null)
                {
                    foreach (var url in uploadedFiles)
                    {
                        await _fileStorageService.DeleteFileAsync(url, folder);
                    }

                    return (false, new List<T>());
                }

                var fileData = uploadResult.Result;

                uploadedFiles.Add(fileData.FileUrl);

                items.Add(factory(fileData));
            }

            return (true, items);
        }

        public async Task<bool> DeleteFilesAsync(List<string> paths, string? folder = "")
        {
            if (paths == null || !paths.Any())
                return true;

            foreach (var path in paths)
            {
                var result = await _fileStorageService.DeleteFileAsync(path, folder);

                if (!result.Success)
                    return false;
            }

            return true;
        }
    }
}
