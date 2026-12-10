using System.Security.Cryptography;
using System.Text;
using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Identity;

/// <summary>Tokens are stored only as SHA-256 hashes: a database leak does not leak usable tokens.</summary>
public static class TokenHash
{
    public static byte[] Of(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw new DomainException("token.empty", "A token is required.");
        }
        return SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }

    /// <summary>A new random token for a link or a refresh cookie (256 bits, URL-safe).</summary>
    public static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    internal static byte[] Check(byte[] hash) =>
        hash is { Length: 32 } ? hash : throw new DomainException("token.hash", "A SHA-256 hash (32 bytes) is required.");
}

/// <summary>
/// One refresh token in a rotation family. Each use replaces it with a new token in the same family; using a
/// token that was already replaced means it was copied, and the whole family is revoked.
/// A family never outlives <see cref="AbsoluteExpiresAt"/> (90 days), however often it is renewed.
/// </summary>
public sealed class RefreshToken : Entity
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromDays(90);

    private RefreshToken() { }

    public RefreshToken(Guid userAccountId, Guid? tenantId, Guid familyId, byte[] tokenHash, DateTime createdAt, DateTime expiresAt,
        DateTime? absoluteExpiresAt = null, string? ipAddress = null, string? userAgent = null)
    {
        if (expiresAt <= createdAt)
        {
            throw new DomainException("refresh-token.expiry", "A token must expire after it is created.");
        }
        UserAccountId = userAccountId;
        TenantId = tenantId;
        FamilyId = familyId;
        TokenHash = Identity.TokenHash.Check(tokenHash);
        CreatedAt = createdAt;
        AbsoluteExpiresAt = absoluteExpiresAt ?? createdAt + AbsoluteLifetime;
        ExpiresAt = expiresAt < AbsoluteExpiresAt ? expiresAt : AbsoluteExpiresAt;
        IpAddress = Clip(ipAddress, 45);
        UserAgent = Clip(userAgent, 300);
    }

    /// <summary>Starts a new session (a new family).</summary>
    public static RefreshToken StartFamily(Guid userAccountId, Guid? tenantId, byte[] tokenHash, DateTime now, string? ipAddress, string? userAgent) =>
        new(userAccountId, tenantId, Guid.NewGuid(), tokenHash, now, now + Lifetime, now + AbsoluteLifetime, ipAddress, userAgent);

    public Guid UserAccountId { get; private set; }

    /// <summary>The tenant the session was signed into (platform column, not ITenantOwned).</summary>
    public Guid? TenantId { get; private set; }

    public Guid FamilyId { get; private set; }
    public byte[] TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime AbsoluteExpiresAt { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public Guid? ReplacedById { get; private set; }

    public bool IsActive(DateTime now) => RevokedAt is null && now < ExpiresAt;

    /// <summary>Replaces this token with its successor (same family, same absolute end) and returns the successor.</summary>
    public RefreshToken Rotate(byte[] newTokenHash, DateTime now, DateTime newExpiresAt, string? ipAddress = null, string? userAgent = null)
    {
        if (!IsActive(now))
        {
            throw new DomainException("refresh-token.inactive", "This token is expired, revoked or already used.");
        }
        var next = new RefreshToken(UserAccountId, TenantId, FamilyId, newTokenHash, now, newExpiresAt, AbsoluteExpiresAt,
            ipAddress ?? IpAddress, userAgent ?? UserAgent);
        RevokedAt = now;
        ReplacedById = next.Id;
        LastUsedAt = now;
        return next;
    }

    public void Revoke(DateTime now) => RevokedAt ??= now;

    private static string? Clip(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];
}

public enum VerificationPurpose : byte
{
    EmailConfirm = 1,
    PasswordReset = 2,
    Invite = 3,
}

/// <summary>A single-use emailed link: confirm email, reset password or accept an invitation.</summary>
public sealed class VerificationToken : Entity
{
    private VerificationToken() { }

    /// <param name="tenantId">Set for invitations: the organization the person is invited to.</param>
    public VerificationToken(Guid userAccountId, VerificationPurpose purpose, byte[] tokenHash, DateTime createdAt, DateTime expiresAt, Guid? tenantId = null)
    {
        TenantId = tenantId;
        if (expiresAt <= createdAt)
        {
            throw new DomainException("verification-token.expiry", "A token must expire after it is created.");
        }
        UserAccountId = userAccountId;
        Purpose = purpose;
        TokenHash = Identity.TokenHash.Check(tokenHash);
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid UserAccountId { get; private set; }
    public Guid? TenantId { get; private set; }
    public VerificationPurpose Purpose { get; private set; }
    public byte[] TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    /// <summary>A newer link of the same kind was sent: this one stops working.</summary>
    public void Void(DateTime now) => UsedAt ??= now;

    public static readonly TimeSpan EmailConfirmLifetime = TimeSpan.FromHours(48);
    public static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromHours(1);
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(7);

    public void Use(VerificationPurpose purpose, DateTime now)
    {
        if (purpose != Purpose || UsedAt is not null || now >= ExpiresAt)
        {
            // One message for every case, so a caller cannot probe which tokens exist.
            throw new DomainException("verification-token.invalid", "This link is invalid or has expired.");
        }
        UsedAt = now;
    }
}

/// <summary>A supplier's portal login, separate from organization users (the portal is post-MVP; the table is ready).</summary>
public sealed class SupplierAccount : Entity
{
    private SupplierAccount() { }

    public SupplierAccount(string email, string passwordHash, string companyName)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new DomainException("supplier-account.email", "A valid email is required.");
        }
        Email = email.Trim();
        NormalizedEmail = Email.ToUpperInvariant();
        PasswordHash = passwordHash;
        CompanyName = string.IsNullOrWhiteSpace(companyName)
            ? throw new DomainException("supplier-account.company", "A company name is required.")
            : companyName.Trim();
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public string Email { get; private set; } = null!;
    public string NormalizedEmail { get; private set; } = null!;

    [AuditIgnore]
    public string PasswordHash { get; private set; } = null!;

    public string CompanyName { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void Deactivate() => IsActive = false;
}
