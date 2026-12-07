using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Identity;

/// <summary>A person's login, global across tenants. Tenant access comes from OrganizationUser memberships.</summary>
public sealed class UserAccount : Entity
{
    private UserAccount() { }

    public UserAccount(string email, string passwordHash, string preferredLanguage)
    {
        Email = email.Trim();
        NormalizedEmail = Email.ToUpperInvariant();
        PasswordHash = passwordHash;
        PreferredLanguage = preferredLanguage;
        SecurityStamp = Guid.NewGuid().ToString("N");
        CreatedAt = DateTime.UtcNow;
    }

    public string Email { get; private set; } = null!;
    public string NormalizedEmail { get; private set; } = null!;
    [AuditIgnore]
    public string PasswordHash { get; private set; } = null!;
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
    public byte[] RowVersion { get; private set; } = [];

    public void ConfirmEmail() => EmailConfirmed = true;

    public void ChangePassword(string newHash)
    {
        PasswordHash = newHash;
        SecurityStamp = Guid.NewGuid().ToString("N"); // invalidates refresh tokens
    }
}
