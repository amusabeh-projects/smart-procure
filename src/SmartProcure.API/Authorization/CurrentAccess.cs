using SmartProcure.Application.Abstractions;

namespace SmartProcure.API.Authorization;

/// <summary>The member's access for this request (set by TenantResolutionMiddleware) and the data scope checks on it.</summary>
public sealed class CurrentAccess : ICurrentAccess, IDataScope
{
    public MemberAccess? Access { get; set; }

    public Guid? MembershipId => Access?.MembershipId;

    public DataScope For(string permission) => Access?.ScopeFor(permission) ?? DataScope.None;

    public void EnsureCovers(string permission, Guid? branchId = null, Guid? departmentId = null, Guid? warehouseId = null, Guid? ownerMembershipId = null)
    {
        if (!For(permission).Covers(branchId, departmentId, warehouseId, ownerMembershipId, MembershipId))
        {
            throw new ForbiddenException(AccessProblems.ScopeForbidden, "This record is outside the branches, departments or stores you work with.");
        }
    }

    public void EnsureOrganizationWide(string permission)
    {
        if (!For(permission).All)
        {
            throw new ForbiddenException(AccessProblems.ScopeForbidden, "Only members with access to the whole organization can do this.");
        }
    }
}
