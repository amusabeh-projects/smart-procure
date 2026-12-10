using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Shared;

namespace SmartProcure.Persistence.Identity;

/// <summary>
/// Platform code (app_platform). The emails themselves are sent by <see cref="AccountEmailHandler"/> from the outbox, which also
/// creates the token, so no usable token is ever stored or logged in plain text.
/// </summary>
public sealed class AccountRecoveryService(PlatformDbContext db, IPasswordHasher hasher, IClock clock) : IAccountRecoveryService
{
    public async Task RequestEmailConfirmationAsync(string email, CancellationToken ct = default)
    {
        var account = await FindAsync(email, ct);
        if (account is { EmailConfirmed: false })
        {
            await PlatformOutbox.EnqueueAsync(db, AccountEmailMessages.EmailConfirmationRequested, new { userAccountId = account.Id }, clock.UtcNow, ct);
        }
    }

    public async Task<bool> ConfirmEmailAsync(string token, CancellationToken ct = default)
    {
        var verification = await UseTokenAsync(token, VerificationPurpose.EmailConfirm, ct);
        if (verification is null) return false;
        var account = await db.UserAccounts.SingleAsync(a => a.Id == verification.UserAccountId, ct);
        account.ConfirmEmail();
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task RequestPasswordResetAsync(string email, CancellationToken ct = default)
    {
        var account = await FindAsync(email, ct);
        if (account is not null)
        {
            await PlatformOutbox.EnqueueAsync(db, AccountEmailMessages.PasswordResetRequested, new { userAccountId = account.Id }, clock.UtcNow, ct);
        }
    }

    public async Task<bool> ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default)
    {
        if (PasswordPolicy.Problem(newPassword) is { } problem)
        {
            throw new DomainException("auth.weak_password", problem);
        }
        var verification = await UseTokenAsync(token, VerificationPurpose.PasswordReset, ct);
        if (verification is null) return false;

        var account = await db.UserAccounts.SingleAsync(a => a.Id == verification.UserAccountId, ct);
        account.ChangePassword(hasher.Hash(newPassword));
        account.ConfirmEmail();          // the link proved the email
        account.RecordSignIn(clock.UtcNow); // clears a lockout
        await RevokeSessionsAsync(account.Id, keep: null, ct);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ChangePasswordAsync(Guid userAccountId, Guid? currentSessionId, string currentPassword, string newPassword,
        CancellationToken ct = default)
    {
        var account = await db.UserAccounts.SingleAsync(a => a.Id == userAccountId, ct);
        if (account.PasswordHash is null || hasher.Verify(account.PasswordHash, currentPassword) == PasswordCheck.Failed)
        {
            return false;
        }
        if (PasswordPolicy.Problem(newPassword) is { } problem)
        {
            throw new DomainException("auth.weak_password", problem);
        }
        account.ChangePassword(hasher.Hash(newPassword));
        await RevokeSessionsAsync(account.Id, keep: currentSessionId, ct); // other devices sign in again
        await db.SaveChangesAsync(ct);
        return true;
    }

    private Task<UserAccount?> FindAsync(string email, CancellationToken ct)
    {
        var normalized = UserAccount.Normalize(email ?? "");
        return db.UserAccounts.SingleOrDefaultAsync(a => a.NormalizedEmail == normalized, ct);
    }

    /// <summary>The token if it is genuine, of this kind, unused and unexpired; it is marked used (saved by the caller).</summary>
    private async Task<VerificationToken?> UseTokenAsync(string token, VerificationPurpose purpose, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var hash = TokenHash.Of(token.Trim());
        var verification = await db.VerificationTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (verification is null) return null;
        try
        {
            verification.Use(purpose, clock.UtcNow);
            return verification;
        }
        catch (DomainException)
        {
            return null;
        }
    }

    private Task<int> RevokeSessionsAsync(Guid userAccountId, Guid? keep, CancellationToken ct)
    {
        var now = clock.UtcNow;
        return db.RefreshTokens
            .Where(t => t.UserAccountId == userAccountId && t.RevokedAt == null && (keep == null || t.FamilyId != keep))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }
}

/// <summary>Queues an outbox message from platform code (app_platform may INSERT into common.OutboxMessages).</summary>
public static class PlatformOutbox
{
    /// <summary>Joins the context's open transaction when there is one, so the message commits with the change that caused it.</summary>
    public static Task<int> EnqueueAsync(PlatformDbContext db, string type, object payload, DateTime now, CancellationToken ct, Guid? tenantId = null)
    {
        var message = new OutboxMessage(tenantId, type, JsonSerializer.Serialize(payload, Interceptors.DomainEventsInterceptor.Json), now);
        return db.Database.ExecuteSqlAsync($"""
            INSERT INTO [common].[OutboxMessages] ([Id], [TenantId], [Type], [Payload], [OccurredAt], [ProcessedAt], [Attempts], [NextAttemptAt], [Error])
            VALUES ({message.Id}, {message.TenantId}, {message.Type}, {message.Payload}, {message.OccurredAt}, NULL, 0, NULL, NULL)
            """, ct);
    }
}
