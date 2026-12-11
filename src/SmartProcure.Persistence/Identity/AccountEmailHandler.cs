using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Identity;

namespace SmartProcure.Persistence.Identity;

/// <summary>
/// Sends the confirmation and password-reset emails. It creates the token here, at sending time, and voids older
/// unused links of the same kind, so a retried message simply sends a fresh link.
/// </summary>
public sealed class AccountEmailHandler(PlatformDbContext db, IEmailSender sender, IAccountEmailTemplates templates, IClock clock,
    IConfiguration configuration) : IOutboxHandler
{
    public bool CanHandle(string type) =>
        type is AccountEmailMessages.EmailConfirmationRequested or AccountEmailMessages.PasswordResetRequested or AccountEmailMessages.AccountExistsNotice;

    public async Task HandleAsync(OutboxEnvelope message, CancellationToken ct)
    {
        var userAccountId = JsonDocument.Parse(message.Payload).RootElement.GetProperty("userAccountId").GetGuid();
        var account = await db.UserAccounts.SingleOrDefaultAsync(a => a.Id == userAccountId, ct);
        if (account is null) return;

        // Links are built from configuration, never from a request's Host header.
        var baseUrl = (configuration["App:PublicUrl"] ?? "http://localhost:4200").TrimEnd('/');
        if (message.Type == AccountEmailMessages.AccountExistsNotice)
        {
            await sender.SendAsync(templates.Render(AccountEmail.AccountExists, account.PreferredLanguage, account.Email, $"{baseUrl}/sign-in"), ct);
            return;
        }

        var (purpose, kind, lifetime, path) = message.Type == AccountEmailMessages.EmailConfirmationRequested
            ? (VerificationPurpose.EmailConfirm, AccountEmail.ConfirmEmail, VerificationToken.EmailConfirmLifetime, "confirm-email")
            : (VerificationPurpose.PasswordReset, AccountEmail.ResetPassword, VerificationToken.PasswordResetLifetime, "reset-password");
        if (purpose == VerificationPurpose.EmailConfirm && account.EmailConfirmed) return; // confirmed meanwhile

        var now = clock.UtcNow;
        foreach (var older in await db.VerificationTokens.Where(t => t.UserAccountId == account.Id && t.Purpose == purpose && t.UsedAt == null).ToListAsync(ct))
        {
            older.Void(now); // one live link per purpose
        }
        var raw = TokenHash.NewToken();
        db.VerificationTokens.Add(new VerificationToken(account.Id, purpose, TokenHash.Of(raw), now, now + lifetime));
        await db.SaveChangesAsync(ct);

        var link = $"{baseUrl}/{path}?token={Uri.EscapeDataString(raw)}";
        await sender.SendAsync(templates.Render(kind, account.PreferredLanguage, account.Email, link), ct);
    }
}
