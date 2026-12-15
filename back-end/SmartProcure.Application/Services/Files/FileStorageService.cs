using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Files;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.FileDTOs;
using SmartProcure.Shared.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SmartProcure.Infrastructure.Interfaces.Common;

namespace SmartProcure.Application.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly IConfiguration _configuration;
        private readonly ILocalizationService _localizationService;
        private readonly IUnitOfWork _unitOfWork;

        public FileStorageService(IConfiguration configuration, ILocalizationService localizationService, IUnitOfWork unitOfWork)
        {
            _configuration = configuration;
            _localizationService = localizationService;
            _unitOfWork = unitOfWork;
        }

        #region Upload

        public async Task<Response<FileUploadResponseDTO>> UploadFileAsync(IFormFile file, string? folder = "")
        {
            var basePath = _configuration["DiskStoragePath"];
            var targetFolder = string.IsNullOrWhiteSpace(folder) ? basePath : Path.Combine(basePath, folder);
            Directory.CreateDirectory(targetFolder);

            // Stored under a random name: organizations never overwrite each other's files and names are not guessable.
            var extension = Path.GetExtension(file.FileName);
            var storedName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(targetFolder, storedName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            var relativePath = string.IsNullOrWhiteSpace(folder)
                ? storedName
                : Path.Combine(folder, storedName).Replace("\\", "/");


            return Response<FileUploadResponseDTO>.SuccessResponse(new FileUploadResponseDTO
            {
                FileName = relativePath,
                FileUrl = GetFileUrl(relativePath)
            });
        }

        public async Task<Response<FileUploadResponseDTO>> UploadFileWithNameAsync(IFormFile file)
        {
            var basePath = _configuration["DiskStoragePath"];
            Directory.CreateDirectory(basePath);

            var fullPath = Path.Combine(basePath, file.FileName);
            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);
            return Response<FileUploadResponseDTO>.SuccessResponse(new FileUploadResponseDTO
            {
                FileName = file.FileName,
                FileUrl = GetFileUrl(file.FileName)
            });
        }

        #endregion

        #region Download

        public async Task<Response<DownloadFileDTO>> Download(string fileName, string? folderName = "")
        {

            fileName = Path.GetFileName(fileName);
            folderName = Path.GetFileName(folderName ?? string.Empty);

            // A file is served only when it belongs to a record of the signed-in user's organization.
            if (!await _unitOfWork.PurchaseRequestAttachmentRepository.AnyAsync(x => x.Path.EndsWith("/" + fileName)))
                return Response<DownloadFileDTO>.FailureResponse(
                    _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            var basePath = _configuration["DiskStoragePath"];
            var fullPath = string.IsNullOrWhiteSpace(folderName) ? Path.Combine(basePath, fileName) : Path.Combine(basePath, folderName, fileName);
            if (!File.Exists(fullPath))
                return Response<DownloadFileDTO>.FailureResponse(
                    _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            var bytes = await File.ReadAllBytesAsync(fullPath);
            return Response<DownloadFileDTO>.SuccessResponse(new DownloadFileDTO
            {
                Bytes = bytes,
                FilePath = fileName
            });

        }

        #endregion

        #region Delete

        public async Task<Response<string>> DeleteFileAsync(string fileName, string? folder = "")
        {
            var basePath = _configuration["DiskStoragePath"];
            var targetFolder = string.IsNullOrWhiteSpace(folder) ? basePath : Path.Combine(basePath, folder);
            var fullPath = Path.Combine(targetFolder, Path.GetFileName(fileName));

            if (File.Exists(fullPath))
                File.Delete(fullPath);

            return Response<string>.SuccessResponse(
                    _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }

        #endregion

        #region Helpers

        public string GetFileUrl(string fileName)
        {
            return $"api/v1/file/download/{fileName}";
        }

        public string GetFilePresignedUrl(string fileName)
        {
            return GetFileUrl(fileName);
        }

        public async Task<long> GetFileSizeAsync(string fileName)
        {
            var basePath = _configuration["DiskStoragePath"];
            var fullPath = Path.Combine(basePath, fileName);
            return File.Exists(fullPath) ? new FileInfo(fullPath).Length : 0;
        }

        #endregion
    }
}
