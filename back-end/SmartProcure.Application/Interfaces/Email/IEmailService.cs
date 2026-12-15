using Microsoft.AspNetCore.Http;

namespace SmartProcure.Application.Interfaces.Email
{
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string body, List<IFormFile>? attachments = null, List<string>? ccEmails = null);
    }
}
