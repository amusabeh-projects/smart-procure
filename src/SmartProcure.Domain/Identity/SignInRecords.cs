using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Identity;

/// <summary>One of the 10 one-time MFA recovery codes of an account, stored as SHA-256.</summary>
public sealed class MfaRecoveryCode : Entity
{
    private MfaRecoveryCode() { }

    public MfaRecoveryCode(Guid userAccountId, byte[] codeHash)
    {
        UserAccountId = userAccountId;
        CodeHash = TokenHash.Check(codeHash);
    }

    public Guid UserAccountId { get; private set; }
    public byte[] CodeHash { get; private set; } = null!;
    public DateTime? UsedAt { get; private set; }

    public void Use(DateTime now)
    {
        if (UsedAt is not null)
        {
            throw new DomainException("mfa.recovery-used", "This recovery code was already used.");
        }
        UsedAt = now;
    }
}

public enum SignInFailure : byte
{
    UnknownAccount = 1,
    WrongPassword = 2,
    LockedOut = 3,
    EmailUnconfirmed = 4,
    MfaFailed = 5,
    NoPassword = 6,
    NoAccess = 7,
}

/// <summary>Every sign-in attempt, kept 180 days: who, from where, and why it failed. Platform data, not tenant-owned.</summary>
public sealed class SignInEvent : Entity
{
    private SignInEvent() { }

    public SignInEvent(Guid? userAccountId, Guid? tenantId, string normalizedEmail, SignInFailure? failure, bool mfaUsed,
        string? ipAddress, string? userAgent, DateTime occurredAt)
    {
        UserAccountId = userAccountId;
        TenantId = tenantId;
        NormalizedEmail = normalizedEmail.Length <= 256 ? normalizedEmail : normalizedEmail[..256];
        Succeeded = failure is null;
        FailureReason = failure;
        MfaUsed = mfaUsed;
        IpAddress = ipAddress is { Length: > 45 } ? ipAddress[..45] : ipAddress;
        UserAgent = userAgent is { Length: > 300 } ? userAgent[..300] : userAgent;
        OccurredAt = occurredAt;
    }

    public Guid? UserAccountId { get; private set; }
    public Guid? TenantId { get; private set; }
    public string NormalizedEmail { get; private set; } = null!;
    public bool Succeeded { get; private set; }
    public SignInFailure? FailureReason { get; private set; }
    public bool MfaUsed { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime OccurredAt { get; private set; }
}
