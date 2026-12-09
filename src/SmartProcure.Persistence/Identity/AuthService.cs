using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;

namespace SmartProcure.Persistence.Identity;

/// <summary>
/// Runs as app_platform. The one cross-tenant read it makes is the person's own memberships (org.OrganizationUsers by
/// UserAccountId), which app_platform may read past RLS; every token it issues is then for exactly one tenant.
/// </summary>
public sealed class AuthService(PlatformDbContext db, IPasswordHasher hasher, IAccessTokenIssuer issuer, IClock clock, IConfiguration configuration)
    : IAuthService
{
    // Verified against unknown emails too, so a wrong email and a wrong password take the same time.
    private static string? _dummyHash;

    private string DummyHash => _dummyHash ??= hasher.Hash("not-a-real-password");

    private TimeSpan ReuseGrace => TimeSpan.FromSeconds(
        int.TryParse(configuration["Auth:RefreshReuseGraceSeconds"], System.Globalization.CultureInfo.InvariantCulture, out var seconds) ? seconds : 30);

    public async Task<SignInResult> SignInAsync(string email, string password, ClientInfo client, CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var normalized = UserAccount.Normalize(email ?? "");
        var account = await db.UserAccounts.SingleOrDefaultAsync(a => a.NormalizedEmail == normalized, ct);

        if (account is null || !account.HasPassword)
        {
            hasher.Verify(DummyHash, password ?? "");
            return await FailAsync(account, normalized, account is null ? SignInFailure.UnknownAccount : SignInFailure.NoPassword, SignInStatus.InvalidCredentials, client, ct);
        }
        if (account.IsLockedOut(now))
        {
            return await FailAsync(account, normalized, SignInFailure.LockedOut, SignInStatus.LockedOut, client, ct);
        }

        var check = hasher.Verify(account.PasswordHash!, password ?? "");
        if (check == PasswordCheck.Failed)
        {
            account.RecordFailedSignIn(now);
            return await FailAsync(account, normalized, SignInFailure.WrongPassword, SignInStatus.InvalidCredentials, client, ct);
        }
        if (check == PasswordCheck.SucceededRehashNeeded)
        {
            account.ChangePassword(hasher.Hash(password!));
        }
        if (!account.EmailConfirmed)
        {
            return await FailAsync(account, normalized, SignInFailure.EmailUnconfirmed, SignInStatus.EmailUnconfirmed, client, ct);
        }
        if (account.MfaEnabled)
        {
            await db.SaveChangesAsync(ct);
            return new SignInResult(SignInStatus.MfaRequired); // the code step arrives with Phase 3 step 2
        }

        // The organization the token is for: the one used last, otherwise the first membership.
        var memberships = await ActiveMembershipsAsync(account.Id, null, ct);
        var lastTenant = await db.RefreshTokens.AsNoTracking()
            .Where(t => t.UserAccountId == account.Id && t.TenantId != null)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => t.TenantId)
            .FirstOrDefaultAsync(ct);
        var membership = memberships.FirstOrDefault(m => m.TenantId == lastTenant) ?? memberships.FirstOrDefault();

        account.RecordSignIn(now);
        var tokens = StartSession(account.Id, membership, mfaUsed: false, client, now);
        db.SignInEvents.Add(new SignInEvent(account.Id, membership?.TenantId, normalized, null, false, client.IpAddress, client.UserAgent, now));
        await db.SaveChangesAsync(ct);
        return new SignInResult(SignInStatus.Succeeded, tokens);
    }

    public async Task<RefreshResult> RefreshAsync(string refreshToken, ClientInfo client, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return new RefreshResult(RefreshStatus.Invalid);
        }
        var now = clock.UtcNow;
        var hash = TokenHash.Of(refreshToken);
        var token = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null)
        {
            return new RefreshResult(RefreshStatus.Invalid);
        }

        if (token.RevokedAt is { } revokedAt)
        {
            if (token.ReplacedById is null)
            {
                return new RefreshResult(RefreshStatus.Invalid); // signed out or revoked
            }
            if (now - revokedAt < ReuseGrace)
            {
                return new RefreshResult(RefreshStatus.InProgress); // another tab rotated it just now
            }
            // An already replaced token came back: it was copied. End the whole session.
            await RevokeFamilyAsync(token.FamilyId, now, ct);
            return new RefreshResult(RefreshStatus.Invalid);
        }
        if (now >= token.ExpiresAt)
        {
            return new RefreshResult(RefreshStatus.Invalid);
        }

        Membership? membership = null;
        if (token.TenantId is { } tenantId)
        {
            membership = (await ActiveMembershipsAsync(token.UserAccountId, tenantId, ct)).SingleOrDefault();
            if (membership is null)
            {
                await RevokeFamilyAsync(token.FamilyId, now, ct); // removed from the organization, or it was suspended
                return new RefreshResult(RefreshStatus.Invalid);
            }
        }

        var raw = TokenHash.NewToken();
        var next = new RefreshToken(token.UserAccountId, token.TenantId, token.FamilyId, TokenHash.Of(raw), now, now + RefreshToken.Lifetime,
            token.AbsoluteExpiresAt, client.IpAddress, client.UserAgent);

        // Insert the successor, then retire the old token only if nobody else did first; the loser backs out.
        var strategy = db.Database.CreateExecutionStrategy();
        var won = await strategy.ExecuteAsync(async cancel =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(cancel);
            db.RefreshTokens.Add(next);
            await db.SaveChangesAsync(cancel);
            var retired = await db.RefreshTokens
                .Where(t => t.Id == token.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.ReplacedById, next.Id)
                    .SetProperty(t => t.LastUsedAt, now), cancel);
            if (retired == 0)
            {
                await tx.RollbackAsync(cancel);
                return false;
            }
            await tx.CommitAsync(cancel);
            return true;
        }, ct);
        db.ChangeTracker.Clear();
        if (!won)
        {
            return new RefreshResult(RefreshStatus.InProgress);
        }

        var access = issuer.Issue(new AccessTokenRequest(token.UserAccountId, membership?.TenantId, membership?.MembershipId,
            membership?.PermissionsVersion, token.FamilyId, MfaUsed: false));
        return new RefreshResult(RefreshStatus.Succeeded,
            new SessionTokens(access.Token, access.ExpiresAt, raw, next.ExpiresAt, membership?.TenantId));
    }

    public async Task SignOutAsync(string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(refreshToken)) return;
        var hash = TokenHash.Of(refreshToken);
        var familyId = await db.RefreshTokens.Where(t => t.TokenHash == hash).Select(t => (Guid?)t.FamilyId).SingleOrDefaultAsync(ct);
        if (familyId is { } family)
        {
            await RevokeFamilyAsync(family, clock.UtcNow, ct);
        }
    }

    public async Task<IReadOnlyList<SessionInfo>> ListSessionsAsync(Guid userAccountId, Guid? currentSessionId, CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var active = await db.RefreshTokens.AsNoTracking()
            .Where(t => t.UserAccountId == userAccountId && t.RevokedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);
        return active
            .Select(t => new SessionInfo(t.FamilyId, t.TenantId, t.AbsoluteExpiresAt - RefreshToken.AbsoluteLifetime, t.CreatedAt,
                t.IpAddress, t.UserAgent, t.FamilyId == currentSessionId))
            .ToList();
    }

    public async Task<bool> RevokeSessionAsync(Guid userAccountId, Guid sessionId, CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var revoked = await db.RefreshTokens
            .Where(t => t.UserAccountId == userAccountId && t.FamilyId == sessionId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
        return revoked > 0;
    }

    public async Task<SessionTokens?> SwitchTenantAsync(Guid userAccountId, Guid currentSessionId, Guid tenantId, bool mfaUsed, ClientInfo client,
        CancellationToken ct = default)
    {
        var membership = (await ActiveMembershipsAsync(userAccountId, tenantId, ct)).SingleOrDefault();
        if (membership is null)
        {
            return null;
        }
        var now = clock.UtcNow;
        await RevokeFamilyAsync(currentSessionId, now, ct, userAccountId); // a token is never valid for two tenants
        var tokens = StartSession(userAccountId, membership, mfaUsed, client, now);
        await db.SaveChangesAsync(ct);
        return tokens;
    }

    private SessionTokens StartSession(Guid userAccountId, Membership? membership, bool mfaUsed, ClientInfo client, DateTime now)
    {
        var raw = TokenHash.NewToken();
        var refresh = RefreshToken.StartFamily(userAccountId, membership?.TenantId, TokenHash.Of(raw), now, client.IpAddress, client.UserAgent);
        db.RefreshTokens.Add(refresh);
        var access = issuer.Issue(new AccessTokenRequest(userAccountId, membership?.TenantId, membership?.MembershipId,
            membership?.PermissionsVersion, refresh.FamilyId, mfaUsed));
        return new SessionTokens(access.Token, access.ExpiresAt, raw, refresh.ExpiresAt, membership?.TenantId);
    }

    private async Task<SignInResult> FailAsync(UserAccount? account, string normalizedEmail, SignInFailure failure, SignInStatus status,
        ClientInfo client, CancellationToken ct)
    {
        db.SignInEvents.Add(new SignInEvent(account?.Id, null, normalizedEmail, failure, false, client.IpAddress, client.UserAgent, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        return new SignInResult(status);
    }

    private Task<int> RevokeFamilyAsync(Guid familyId, DateTime now, CancellationToken ct, Guid? userAccountId = null) =>
        db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null && (userAccountId == null || t.UserAccountId == userAccountId))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);

    /// <summary>Active memberships in tenants that are not suspended, optionally in one tenant only.</summary>
    private async Task<List<Membership>> ActiveMembershipsAsync(Guid userAccountId, Guid? tenantId, CancellationToken ct)
    {
        const byte active = (byte)MemberStatus.Active, suspended = (byte)TenantState.Suspended;
        var rows = tenantId is { } only
            ? db.Database.SqlQuery<Membership>($"""
                SELECT m.[Id] AS [MembershipId], m.[TenantId], m.[PermissionsVersion]
                FROM [org].[OrganizationUsers] m JOIN [platform].[Tenants] t ON t.[Id] = m.[TenantId]
                WHERE m.[UserAccountId] = {userAccountId} AND m.[TenantId] = {only} AND m.[Status] = {active} AND t.[State] <> {suspended}
                """)
            : db.Database.SqlQuery<Membership>($"""
                SELECT m.[Id] AS [MembershipId], m.[TenantId], m.[PermissionsVersion]
                FROM [org].[OrganizationUsers] m JOIN [platform].[Tenants] t ON t.[Id] = m.[TenantId]
                WHERE m.[UserAccountId] = {userAccountId} AND m.[Status] = {active} AND t.[State] <> {suspended}
                ORDER BY t.[Name]
                """);
        return await rows.ToListAsync(ct);
    }

    internal sealed class Membership
    {
        public Guid MembershipId { get; set; }
        public Guid TenantId { get; set; }
        public int PermissionsVersion { get; set; }
    }
}
