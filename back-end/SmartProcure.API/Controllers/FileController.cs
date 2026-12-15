using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.Files;
using SmartProcure.Domain.DTOs.FileDTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MimeKit;

namespace SmartProcure.API.Controllers
{
    public class FileController : ApiController
    {
        private readonly IFileStorageService _fileStorageService;

        public FileController(IFileStorageService fileStorageService)
        {
            _fileStorageService = fileStorageService;
        }

        [HttpGet("download/{folderName}/{filename}")]
        public async Task<IActionResult> Donwload(string filename, string? folderName = "")
        {
            var result = await _fileStorageService.Download(filename, folderName);
            return result.Success ? File(result.Result.Bytes, MimeTypes.GetMimeType(result.Result.FilePath)) : BadRequest(result.Message);
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile([FromForm] FileUploadRequest request)
        {
            var result = await _fileStorageService.UploadFileAsync(request.File);
            return HandleResponse(result);
        }

    }
}
