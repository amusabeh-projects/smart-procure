namespace SmartProcure.Application.Abstractions;

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);

/// <summary>Delivers one email. SMTP (Mailpit) locally, Azure Communication Services in Azure (Email:Provider).</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}

public enum AccountEmail
{
    ConfirmEmail,
    ResetPassword,

    /// <summary>Someone signed up with an email that already has an account.</summary>
    AccountExists,

    /// <summary>An organization invited this email (needs the organization's name).</summary>
    Invite,
}

/// <summary>Renders the account emails in the person's language (English, or Arabic right-to-left).</summary>
public interface IAccountEmailTemplates
{
    EmailMessage Render(AccountEmail kind, string language, string to, string link, string? organization = null);
}

/// <summary>Email confirmation and password recovery (Phase 3 spec sections 2 and 10). Never reveals whether an email exists.</summary>
public interface IAccountRecoveryService
{
    Task RequestEmailConfirmationAsync(string email, CancellationToken ct = default);
    Task<bool> ConfirmEmailAsync(string token, CancellationToken ct = default);
    Task RequestPasswordResetAsync(string email, CancellationToken ct = default);

    /// <exception cref="Domain.Common.DomainException">auth.weak_password</exception>
    Task<bool> ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default);

    /// <returns>False when the current password is wrong.</returns>
    Task<bool> ChangePasswordAsync(Guid userAccountId, Guid? currentSessionId, string currentPassword, string newPassword, CancellationToken ct = default);
}

/// <summary>Outbox message types for account emails. Payloads carry ids only, never a token.</summary>
public static class AccountEmailMessages
{
    public const string EmailConfirmationRequested = "EmailConfirmationRequested";
    public const string PasswordResetRequested = "PasswordResetRequested";
    public const string AccountExistsNotice = "AccountExistsNotice";
}
