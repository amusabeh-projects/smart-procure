using System.Net.Mail;
using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Configuration;
using SmartProcure.Application.Abstractions;
using AppEmail = SmartProcure.Application.Abstractions.EmailMessage;

namespace SmartProcure.Infrastructure.Email;

/// <summary>Local development: SMTP to Mailpit (docker-compose), inbox at http://localhost:8025.</summary>
public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendAsync(AppEmail message, CancellationToken ct = default)
    {
        var email = configuration.GetSection("Email");
        using var client = new SmtpClient(email["Smtp:Host"] ?? "localhost", int.Parse(email["Smtp:Port"] ?? "1025", System.Globalization.CultureInfo.InvariantCulture));
        using var mail = new MailMessage
        {
            From = new MailAddress(email["From"] ?? "no-reply@smartprocure.app", email["FromName"] ?? "SmartProcure"),
            Subject = message.Subject,
            Body = message.TextBody,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8,
        };
        mail.To.Add(message.To);
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.HtmlBody, System.Text.Encoding.UTF8, "text/html"));
        await client.SendMailAsync(mail, ct);
    }
}

/// <summary>Staging and production: Azure Communication Services Email (approved Phase 3 decision).</summary>
public sealed class AcsEmailSender(IConfiguration configuration) : IEmailSender
{
    private readonly Lazy<EmailClient> _client = new(() => new EmailClient(configuration["Email:Acs:ConnectionString"]
        ?? throw new InvalidOperationException("Email:Acs:ConnectionString is not configured.")));

    public async Task SendAsync(AppEmail message, CancellationToken ct = default)
    {
        var content = new EmailContent(message.Subject) { Html = message.HtmlBody, PlainText = message.TextBody };
        var mail = new Azure.Communication.Email.EmailMessage(configuration["Email:From"] ?? "no-reply@smartprocure.app", message.To, content);
        await _client.Value.SendAsync(WaitUntil.Started, mail, ct); // the service queues and retries delivery itself
    }
}
