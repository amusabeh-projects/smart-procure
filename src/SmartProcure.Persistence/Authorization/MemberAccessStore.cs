using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;

namespace SmartProcure.Persistence.Authorization;

/// <summary>
/// Effective permissions (Phase 3 spec section 6): the union of the member's roles' permissions, kept only for modules
/// that are switched on for the tenant and included in its plan. An Owner role grants every tenant permission in the
/// catalog, so new permissions reach owners without a data change. Cached per member for 60 seconds; changes call
/// <see cref="Invalidate"/> or <see cref="InvalidateTenant"/>, and the token's pv catches the rest.
/// </summary>
public sealed class MemberAccessStore(AppDbContext app, PlatformDbContext platform, IMemoryCache cache) : IMemberAccessStore
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    private static readonly string[] TenantPermissions =
        PlatformCatalog.AllPermissions.Where(p => !PlatformCatalog.IsPlatformPermission(p)).ToArray();

    private static readonly string[] CoreModules = PlatformCatalog.AllModules
        .Where(m => m.IsCore && m.Code != PlatformCatalog.Modules.Platform)
        .Select(m => m.Code)
        .ToArray();

    public async Task<MemberAccess?> GetAsync(Guid tenantId, Guid membershipId, CancellationToken ct = default)
    {
        var key = Key(tenantId, membershipId);
        if (cache.TryGetValue(key, out MemberAccess? cached) && cached is not null)
        {
            return cached;
        }

        var access = await LoadAsync(tenantId, membershipId, ct);
        if (access is not null)
        {
            cache.Set(key, access, Ttl);
        }
        return access;
    }

    public void Invalidate(Guid tenantId, Guid membershipId) => cache.Remove(Key(tenantId, membershipId));

    public void InvalidateTenant(Guid tenantId)
    {
        // Every cached member of the tenant is keyed by this generation; bumping it orphans them (they expire on their own).
        var generationKey = GenerationKey(tenantId);
        cache.Set(generationKey, Generation(tenantId) + 1);
    }

    private string Key(Guid tenantId, Guid membershipId) => $"access:{tenantId:N}:{Generation(tenantId)}:{membershipId:N}";

    private long Generation(Guid tenantId) => cache.TryGetValue(GenerationKey(tenantId), out long generation) ? generation : 0;

    private static string GenerationKey(Guid tenantId) => $"access-gen:{tenantId:N}";

    private async Task<MemberAccess?> LoadAsync(Guid tenantId, Guid membershipId, CancellationToken ct)
    {
        // The tenant is already set for this scope, so the query filters and RLS limit every read to it.
        var member = await app.OrganizationUsers.AsNoTracking()
            .Where(m => m.Id == membershipId)
            .Select(m => new { m.Status, m.PermissionsVersion })
            .SingleOrDefaultAsync(ct);
        if (member is null)
        {
            return null;
        }

        // Soft-deleted roles drop out through the query filter.
        var assignments = await (
                from a in app.UserRoleAssignments.AsNoTracking()
                join r in app.Roles.AsNoTracking() on a.RoleId equals r.Id
                where a.OrganizationUserId == membershipId
                select new { a.RoleId, a.ScopeType, a.ScopeId, r.IsOwner })
            .ToListAsync(ct);

        var roleIds = assignments.Where(a => !a.IsOwner).Select(a => a.RoleId).Distinct().ToList();
        var grants = roleIds.Count == 0
            ? []
            : await app.Set<RolePermission>().AsNoTracking()
                .Where(p => roleIds.Contains(p.RoleId))
                .Select(p => new { p.RoleId, p.PermissionCode })
                .ToListAsync(ct);
        var grantsByRole = grants.ToLookup(g => g.RoleId, g => g.PermissionCode);

        var modules = await EnabledModulesAsync(tenantId, ct);

        var scopes = new Dictionary<string, List<(ScopeType, Guid?)>>(StringComparer.Ordinal);
        foreach (var assignment in assignments)
        {
            var codes = assignment.IsOwner ? TenantPermissions : grantsByRole[assignment.RoleId];
            foreach (var code in codes)
            {
                // Platform permissions never reach tenant members, and a switched-off module grants nothing.
                if (PlatformCatalog.IsPlatformPermission(code) || !modules.Contains(code.Split('.')[0]))
                {
                    continue;
                }
                if (!scopes.TryGetValue(code, out var list))
                {
                    scopes[code] = list = [];
                }
                list.Add((assignment.ScopeType, assignment.ScopeId));
            }
        }

        return new MemberAccess(tenantId, membershipId, member.Status, member.PermissionsVersion,
            scopes.ToDictionary(kv => kv.Key, kv => DataScope.Of(kv.Value), StringComparer.Ordinal),
            modules);
    }

    /// <summary>Core modules, plus modules switched on for the tenant that its current plan includes.</summary>
    private async Task<IReadOnlySet<string>> EnabledModulesAsync(Guid tenantId, CancellationToken ct)
    {
        var switchedOn = await app.TenantModules.AsNoTracking()
            .Where(m => m.IsEnabled)
            .Select(m => m.ModuleCode)
            .ToListAsync(ct);

        var inPlan = await (
                from s in platform.Subscriptions.AsNoTracking()
                join f in platform.PlanFeatures.AsNoTracking() on s.PlanId equals f.PlanId
                where s.TenantId == tenantId && s.IsCurrent && f.FeatureCode == null
                select f.ModuleCode)
            .ToListAsync(ct);

        var enabled = new HashSet<string>(CoreModules, StringComparer.Ordinal);
        enabled.UnionWith(switchedOn.Intersect(inPlan, StringComparer.Ordinal));
        return enabled;
    }
}
