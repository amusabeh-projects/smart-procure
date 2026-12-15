using SmartProcure.Application.Interfaces.Email;
using SmartProcure.Shared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.Net.Mail;

namespace SmartProcure.Application.Services.Email
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public async Task SendAsync(string to, string subject, string body, List<IFormFile>? attachments = null, List<string>? ccEmails = null)
        {
            using var smtpClient = new SmtpClient(_settings.SmtpHost, _settings.Port);

            var mail = new MailMessage
            {
                From = new MailAddress(_settings.From),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            mail.Bcc.Add(_settings.ManagerEmail);
            mail.To.Add(to);

            if (ccEmails != null)
            {
                foreach (var email in ccEmails)
                {
                    mail.CC.Add(email);
                }
            }

            if (attachments != null)
            {
                foreach (var file in attachments)
                {
                    var stream = file.OpenReadStream();
                    mail.Attachments.Add(new Attachment(stream, file.FileName, file.ContentType));
                }
            }

            await smtpClient.SendMailAsync(mail);
        }
    }
}
