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
    MfaRequired,
}

public sealed record SignInResult(SignInStatus Status, SessionTokens? Tokens = null);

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

    /// <returns>Null when the person has no active membership in that tenant (or it is suspended).</returns>
    Task<SessionTokens?> SwitchTenantAsync(Guid userAccountId, Guid currentSessionId, Guid tenantId, bool mfaUsed, ClientInfo client, CancellationToken ct = default);
}
