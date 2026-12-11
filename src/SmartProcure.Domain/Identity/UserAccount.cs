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

    /// <summary>The last TOTP step accepted, so the same code can never be used twice.</summary>
    public long? MfaLastTimeStep { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    public bool HasPassword => PasswordHash is not null;

    public bool IsLockedOut(DateTime now) => LockoutEndsAt is { } ends && ends > now;

    public void ConfirmEmail() => EmailConfirmed = true;

    public void SetPreferredLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language) || language.Length > 10)
        {
            throw new DomainException("account.language", "A language code is required.");
        }
        PreferredLanguage = language.Trim().ToLowerInvariant();
    }

    public void ChangePassword(string newHash)
    {
        PasswordHash = newHash;
        SecurityStamp = Guid.NewGuid().ToString("N"); // invalidates refresh tokens
    }

    /// <summary>Stores a new, not yet active authenticator secret (encrypted by the caller). Replaces an unfinished setup.</summary>
    public void StartMfaSetup(string protectedSecret)
    {
        if (MfaEnabled)
        {
            throw new DomainException("mfa.already-enabled", "Two-step sign-in is already on. Turn it off first to change the app.");
        }
        MfaSecretProtected = protectedSecret;
        MfaLastTimeStep = null;
    }

    /// <summary>Turns MFA on after the first correct code from the new secret.</summary>
    public void EnableMfa(long acceptedStep)
    {
        if (MfaSecretProtected is null)
        {
            throw new DomainException("mfa.no-setup", "Start the setup first.");
        }
        MfaEnabled = true;
        MfaLastTimeStep = acceptedStep;
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    public void AcceptMfaStep(long step) => MfaLastTimeStep = step;

    public void DisableMfa()
    {
        MfaEnabled = false;
        MfaSecretProtected = null;
        MfaLastTimeStep = null;
        SecurityStamp = Guid.NewGuid().ToString("N");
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
