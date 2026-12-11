using SmartProcure.Domain.Common;

namespace SmartProcure.Application.Abstractions;

// Phase 3 spec section 6. Every endpoint names one permission; a request passes only if the member holds it, its module
// is on and in the plan, and the tenant state allows the action. Role names are never checked in code.

/// <summary>
/// The rows a member may see or act on for one permission: the union of the scopes of the role assignments whose role
/// grants it. <see cref="All"/> is the Organization scope.
/// </summary>
public sealed record DataScope(bool All, IReadOnlySet<Guid> Branches, IReadOnlySet<Guid> Departments, IReadOnlySet<Guid> Warehouses, bool Own)
{
    private static readonly IReadOnlySet<Guid> NoIds = new HashSet<Guid>();

    public static readonly DataScope None = new(false, NoIds, NoIds, NoIds, false);
    public static readonly DataScope Everything = new(true, NoIds, NoIds, NoIds, false);

    public bool IsEmpty => !All && !Own && Branches.Count == 0 && Departments.Count == 0 && Warehouses.Count == 0;

    /// <summary>
    /// True when a record with these attributes is inside the scope. Pass every attribute the record has (a warehouse's
    /// branch too), so a branch manager also covers that branch's stores.
    /// </summary>
    public bool Covers(Guid? branchId = null, Guid? departmentId = null, Guid? warehouseId = null, Guid? ownerMembershipId = null, Guid? me = null) =>
        All
        || (branchId is { } b && Branches.Contains(b))
        || (departmentId is { } d && Departments.Contains(d))
        || (warehouseId is { } w && Warehouses.Contains(w))
        || (Own && ownerMembershipId is { } o && me is { } m && o == m);

    public static DataScope Of(IEnumerable<(ScopeType Type, Guid? Id)> assignments)
    {
        bool all = false, own = false;
        HashSet<Guid> branches = [], departments = [], warehouses = [];
        foreach (var (type, id) in assignments)
        {
            switch (type)
            {
                case ScopeType.Organization: all = true; break;
                case ScopeType.Own: own = true; break;
                case ScopeType.Branch when id is { } b: branches.Add(b); break;
                case ScopeType.Department when id is { } d: departments.Add(d); break;
                case ScopeType.Warehouse when id is { } w: warehouses.Add(w); break;
            }
        }
        return all ? Everything : new DataScope(false, branches, departments, warehouses, own);
    }
}

/// <summary>What one member may do right now: effective permissions (already filtered to enabled modules) and their scopes.</summary>
public sealed record MemberAccess(
    Guid TenantId,
    Guid MembershipId,
    MemberStatus Status,
    int PermissionsVersion,
    IReadOnlyDictionary<string, DataScope> Permissions,
    IReadOnlySet<string> EnabledModules)
{
    public bool IsActive => Status == MemberStatus.Active;

    public bool Has(string permission) => Permissions.ContainsKey(permission);

    public bool ModuleEnabled(string permission) => EnabledModules.Contains(permission.Split('.')[0]);

    public DataScope ScopeFor(string permission) => Permissions.TryGetValue(permission, out var scope) ? scope : DataScope.None;
}

/// <summary>Computes and caches <see cref="MemberAccess"/> (60 seconds, cleared on change). Runs with the tenant already set.</summary>
public interface IMemberAccessStore
{
    Task<MemberAccess?> GetAsync(Guid tenantId, Guid membershipId, CancellationToken ct = default);

    /// <summary>Call after changing a member's roles, status or PermissionsVersion.</summary>
    void Invalidate(Guid tenantId, Guid membershipId);

    /// <summary>Call after changing anything that affects every member: roles' permissions, modules, the plan.</summary>
    void InvalidateTenant(Guid tenantId);
}

/// <summary>The signed-in member's access for this request, loaded by the API before authorization.</summary>
public interface ICurrentAccess
{
    MemberAccess? Access { get; }
}

/// <summary>Data scope checks for handlers. Reads the current member's access; no database call.</summary>
public interface IDataScope
{
    /// <summary>The scope the member has for this permission (<see cref="DataScope.None"/> when they don't hold it).</summary>
    DataScope For(string permission);

    /// <summary>The current membership, for Own scopes.</summary>
    Guid? MembershipId { get; }

    /// <summary>Throws <see cref="ForbiddenException"/> unless the record is inside the member's scope for the permission.</summary>
    void EnsureCovers(string permission, Guid? branchId = null, Guid? departmentId = null, Guid? warehouseId = null, Guid? ownerMembershipId = null);

    /// <summary>Throws <see cref="ForbiddenException"/> unless the member has the Organization scope (for creating shared records).</summary>
    void EnsureOrganizationWide(string permission);
}

/// <summary>The caller may not do this (403). Not for records of another tenant, which are always 404.</summary>
public sealed class ForbiddenException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

// /me (spec section 6).

public sealed record MeAccount(Guid Id, string Email, string PreferredLanguage, bool MfaEnabled, bool HasPassword);

public sealed record MeOrganization(Guid TenantId, string Name, string Slug, TenantState State, Guid? MembershipId, string? DisplayName);

public sealed record MeMembership(Guid TenantId, string Name, string Slug, TenantState State, Guid MembershipId, string DisplayName, bool IsCurrent);

public sealed record MeResponse(MeAccount Account, MeOrganization? Organization, IReadOnlyList<MeMembership> Memberships);

public sealed record MeUpdate(string? DisplayName, string? PreferredLanguage);

public interface IMeService
{
    Task<MeResponse?> GetAsync(Guid userAccountId, Guid? currentTenantId, CancellationToken ct = default);

    /// <summary>Language on the account; display name on the current membership (names are per organization).</summary>
    Task UpdateAsync(Guid userAccountId, Guid? currentTenantId, Guid? membershipId, MeUpdate update, CancellationToken ct = default);
}
