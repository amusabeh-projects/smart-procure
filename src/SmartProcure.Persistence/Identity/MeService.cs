using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;

namespace SmartProcure.Persistence.Identity;

/// <summary>
/// GET and PATCH /me. The account and the membership list are platform reads (the person's own memberships across
/// tenants, as in AuthService); the display name is per organization, so it is changed through the tenant context.
/// </summary>
public sealed class MeService(PlatformDbContext platform, AppDbContext app) : IMeService
{
    private static readonly string[] Languages = ["en", "ar"];

    public async Task<MeResponse?> GetAsync(Guid userAccountId, Guid? currentTenantId, CancellationToken ct = default)
    {
        var account = await platform.UserAccounts.AsNoTracking()
            .Where(a => a.Id == userAccountId)
            .Select(a => new MeAccount(a.Id, a.Email, a.PreferredLanguage, a.MfaEnabled, a.PasswordHash != null))
            .SingleOrDefaultAsync(ct);
        if (account is null)
        {
            return null;
        }

        const byte active = (byte)MemberStatus.Active;
        var rows = await platform.Database.SqlQuery<MembershipRow>($"""
            SELECT t.[Id] AS [TenantId], t.[Name], t.[Slug], t.[State], m.[Id] AS [MembershipId], m.[DisplayName]
            FROM [org].[OrganizationUsers] m JOIN [platform].[Tenants] t ON t.[Id] = m.[TenantId]
            WHERE m.[UserAccountId] = {userAccountId} AND m.[Status] = {active}
            ORDER BY t.[Name]
            """).ToListAsync(ct);

        var memberships = rows
            .Select(r => new MeMembership(r.TenantId, r.Name, r.Slug, (TenantState)r.State, r.MembershipId, r.DisplayName, r.TenantId == currentTenantId))
            .ToList();

        MeOrganization? organization = null;
        if (currentTenantId is { } tenantId)
        {
            var current = memberships.FirstOrDefault(m => m.TenantId == tenantId);
            organization = current is not null
                ? new MeOrganization(current.TenantId, current.Name, current.Slug, current.State, current.MembershipId, current.DisplayName)
                : await platform.Tenants.AsNoTracking()
                    .Where(t => t.Id == tenantId)
                    .Select(t => new MeOrganization(t.Id, t.Name, t.Slug, t.State, null, null))
                    .SingleOrDefaultAsync(ct);
        }

        return new MeResponse(account, organization, memberships);
    }

    public async Task UpdateAsync(Guid userAccountId, Guid? currentTenantId, Guid? membershipId, MeUpdate update, CancellationToken ct = default)
    {
        if (update.PreferredLanguage is { } language)
        {
            language = language.Trim().ToLowerInvariant();
            if (!Languages.Contains(language))
            {
                throw new DomainException("me.language", "The language must be en or ar.");
            }
            var account = await platform.UserAccounts.SingleAsync(a => a.Id == userAccountId, ct);
            account.SetPreferredLanguage(language);
            await platform.SaveChangesAsync(ct);
        }

        if (update.DisplayName is { } name)
        {
            if (currentTenantId is null || membershipId is not { } mid)
            {
                throw new DomainException("me.no_organization", "Choose an organization before changing the name it shows.");
            }
            var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.Id == mid && m.UserAccountId == userAccountId, ct)
                ?? throw new DomainException("me.no_organization", "You are not a member of this organization.");
            member.Rename(name);
            await app.SaveChangesAsync(ct);
        }
    }

    internal sealed class MembershipRow
    {
        public Guid TenantId { get; set; }
        public string Name { get; set; } = "";
        public string Slug { get; set; } = "";
        public byte State { get; set; }
        public Guid MembershipId { get; set; }
        public string DisplayName { get; set; } = "";
    }
}
