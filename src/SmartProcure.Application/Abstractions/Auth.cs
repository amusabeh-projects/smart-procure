namespace SmartProcure.Application.Abstractions;

public enum PasswordCheck
{
    Failed,
    Succeeded,
    SucceededRehashNeeded,
}

public interface IPasswordHasher
{
    string Hash(string password);
    PasswordCheck Verify(string hash, string password);
}

/// <param name="SessionId">The refresh-token family, sent as the "sid" claim.</param>
public sealed record AccessTokenRequest(Guid UserAccountId, Guid? TenantId, Guid? MembershipId, int? PermissionsVersion, Guid SessionId, bool MfaUsed);

public sealed record IssuedAccessToken(string Token, DateTime ExpiresAt);

/// <summary>Signs access tokens (implemented in the API, which owns the signing key).</summary>
public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(AccessTokenRequest request);
}

public sealed record ClientInfo(string? IpAddress, string? UserAgent);

/// <param name="RefreshToken">The raw token: goes only into the HttpOnly cookie, never into a response body or a log.</param>
public sealed record SessionTokens(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, Guid? TenantId);

public enum SignInStatus
{
    Succeeded,
    InvalidCredentials,
    LockedOut,
    EmailUnconfirmed,

    /// <summary>Password correct; send the code with the challenge to /auth/mfa/verify.</summary>
    MfaRequired,

    /// <summary>Password correct, but this person must use MFA (an Owner or platform admin) and has not set it up yet.</summary>
    MfaSetupRequired,
}

/// <param name="Challenge">For MfaRequired and MfaSetupRequired: a 5-minute token that only the MFA endpoints accept.</param>
public sealed record SignInResult(SignInStatus Status, SessionTokens? Tokens = null, string? Challenge = null);

public sealed record MfaSetup(string Secret, string SetupUri);

/// <param name="Tokens">Set when the setup finished a sign-in (it started with a setup challenge).</param>
public sealed record MfaEnabled(IReadOnlyList<string> RecoveryCodes, SessionTokens? Tokens);

/// <summary>Encrypts secrets at rest and signs short-lived challenges (ASP.NET Data Protection).</summary>
public interface ISecretProtector
{
    string Protect(string value);
    string Unprotect(string protectedValue);
    string ProtectFor(string purpose, string value, TimeSpan lifetime);

    /// <returns>Null when the token is forged, for another purpose, or expired.</returns>
    string? UnprotectFor(string purpose, string token);
}

public enum RefreshStatus
{
    Succeeded,
    Invalid,

    /// <summary>Another request rotated this token a moment ago (a second tab): retry shortly, nothing was revoked.</summary>
    InProgress,
}

public sealed record RefreshResult(RefreshStatus Status, SessionTokens? Tokens = null);

public sealed record SessionInfo(Guid SessionId, Guid? TenantId, DateTime StartedAt, DateTime? LastUsedAt, string? IpAddress, string? UserAgent, bool IsCurrent);

/// <summary>
/// Sign-in, refresh-token rotation, sign-out and sessions (Phase 3 spec, sections 1 and 2). Platform code: it runs on
/// PlatformDbContext (app_platform) because the tenant is not known until the person is signed in.
/// </summary>
public interface IAuthService
{
    Task<SignInResult> SignInAsync(string email, string password, ClientInfo client, CancellationToken ct = default);
    Task<RefreshResult> RefreshAsync(string refreshToken, ClientInfo client, CancellationToken ct = default);
    Task SignOutAsync(string? refreshToken, CancellationToken ct = default);
    Task<IReadOnlyList<SessionInfo>> ListSessionsAsync(Guid userAccountId, Guid? currentSessionId, CancellationToken ct = default);
    Task<bool> RevokeSessionAsync(Guid userAccountId, Guid sessionId, CancellationToken ct = default);

    /// <summary>Second step of sign-in: an authenticator code or a recovery code.</summary>
    Task<SignInResult> VerifyMfaAsync(string challenge, string code, ClientInfo client, CancellationToken ct = default);

    /// <summary>For a signed-in person (<paramref name="userAccountId"/>) or one holding a setup challenge.</summary>
    Task<MfaSetup> StartMfaSetupAsync(Guid? userAccountId, string? setupChallenge, CancellationToken ct = default);

    /// <returns>Null when the code is wrong.</returns>
    Task<MfaEnabled?> EnableMfaAsync(Guid? userAccountId, string? setupChallenge, string code, ClientInfo client, CancellationToken ct = default);

    /// <summary>Needs the password and a current code; refused for Owners and platform admins.</summary>
    Task DisableMfaAsync(Guid userAccountId, string password, string code, CancellationToken ct = default);

    /// <returns>Null when the person has no active membership in that tenant (or it is suspended).</returns>
    Task<SessionTokens?> SwitchTenantAsync(Guid userAccountId, Guid currentSessionId, Guid tenantId, bool mfaUsed, ClientInfo client, CancellationToken ct = default);
}
