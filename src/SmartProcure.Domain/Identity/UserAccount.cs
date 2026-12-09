using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Identity;

/// <summary>A person's login, global across tenants. Tenant access comes from OrganizationUser memberships.</summary>
public sealed class UserAccount : Entity
{
    public const int MaxFailedSignIns = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private UserAccount() { }

    /// <param name="passwordHash">Null for someone invited who has not chosen a password yet.</param>
    public UserAccount(string email, string? passwordHash, string preferredLanguage)
    {
        Email = email.Trim();
        NormalizedEmail = Normalize(Email);
        PasswordHash = passwordHash;
        PreferredLanguage = preferredLanguage;
        SecurityStamp = Guid.NewGuid().ToString("N");
        CreatedAt = DateTime.UtcNow;
    }

    public string Email { get; private set; } = null!;
    public string NormalizedEmail { get; private set; } = null!;
    [AuditIgnore]
    public string? PasswordHash { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public bool MfaEnabled { get; private set; }
    [AuditIgnore]
    public string? MfaSecretProtected { get; private set; }
    public DateTime? LockoutEndsAt { get; private set; }
    public int FailedCount { get; private set; }
    public string PreferredLanguage { get; private set; } = "en";
    [AuditIgnore]
    public string SecurityStamp { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastSignInAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    public bool HasPassword => PasswordHash is not null;

    public bool IsLockedOut(DateTime now) => LockoutEndsAt is { } ends && ends > now;

    public void ConfirmEmail() => EmailConfirmed = true;

    public void ChangePassword(string newHash)
    {
        PasswordHash = newHash;
        SecurityStamp = Guid.NewGuid().ToString("N"); // invalidates refresh tokens
    }

    /// <summary>Counts a wrong password or code; the fifth in a row locks the account for 15 minutes.</summary>
    public void RecordFailedSignIn(DateTime now)
    {
        FailedCount++;
        if (FailedCount >= MaxFailedSignIns)
        {
            LockoutEndsAt = now + LockoutDuration;
            FailedCount = 0;
        }
    }

    public void RecordSignIn(DateTime now)
    {
        FailedCount = 0;
        LockoutEndsAt = null;
        LastSignInAt = now;
    }
}
