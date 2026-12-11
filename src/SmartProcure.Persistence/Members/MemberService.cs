using System.Net.Mail;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;
using SmartProcure.Domain.Shared;
using SmartProcure.Persistence.Interceptors;
using P = SmartProcure.Domain.Platform.PlatformCatalog.Permissions;

namespace SmartProcure.Persistence.Members;

/// <summary>
/// Members of the current organization (Phase 3 spec section 5). Tenant rows go through AppDbContext; the person's
/// account, sessions and links are platform rows. Rules:
/// you grant only permissions (and scopes) you hold yourself; the Owner role is never granted by invitation; an
/// organization keeps at least one active owner; invited and active members count against the plan's Users limit;
/// disabling bumps PermissionsVersion and revokes the person's sessions in this organization only.
/// </summary>
public sealed class MemberService(AppDbContext app, PlatformDbContext platform, ITenantContext tenant, ICurrentAccess current,
    IMemberAccessStore accessStore, IPlanLimits limits, IClock clock) : IMemberService
{
    private Guid TenantId => tenant.RequiredTenantId;

    private MemberAccess Me => current.Access
        ?? throw new ForbiddenException("auth.no_membership", "You are not an active member of this organization.");

    public async Task<IReadOnlyList<MemberDto>> ListAsync(MemberFilter filter, CancellationToken ct = default)
    {
        var visible = Me.ScopeFor(P.OrganizationUserView);
        var query = app.OrganizationUsers.AsNoTracking();
        if (filter.Status is { } status)
        {
            query = query.Where(m => m.Status == status);
        }
        if (!visible.All)
        {
            // Scoped user managers see the members placed in their branches (and themselves).
            var branches = visible.Branches.ToList();
            var me = Me.MembershipId;
            query = query.Where(m => (m.DefaultBranchId != null && branches.Contains(m.DefaultBranchId.Value)) || m.Id == me);
        }
        var members = await query.OrderBy(m => m.DisplayName).ToListAsync(ct);
        var memberIds = members.Select(m => m.Id).ToList();

        var roles = await (
                from a in app.UserRoleAssignments.AsNoTracking()
                join r in app.Roles.AsNoTracking() on a.RoleId equals r.Id
                where memberIds.Contains(a.OrganizationUserId)
                select new { a.OrganizationUserId, a.RoleId, r.Code, r.Name, r.IsOwner, a.ScopeType, a.ScopeId })
            .ToListAsync(ct);
        var rolesByMember = roles.ToLookup(r => r.OrganizationUserId);

        var accountIds = members.Select(m => m.UserAccountId).Distinct().ToList();
        var accounts = await platform.UserAccounts.AsNoTracking()
            .Where(a => accountIds.Contains(a.Id))
            .Select(a => new { a.Id, a.Email, a.MfaEnabled })
            .ToDictionaryAsync(a => a.Id, ct);

        var result = members.Select(m =>
        {
            var account = accounts.GetValueOrDefault(m.UserAccountId);
            var mine = rolesByMember[m.Id].ToList();
            return new MemberDto(m.Id, m.DisplayName, account?.Email ?? "", m.Status, mine.Any(r => r.IsOwner), account?.MfaEnabled ?? false,
                m.DefaultBranchId, m.ManagerId,
                mine.Select(r => new MemberRole(r.RoleId, r.Code, r.Name.Get(filter.Language), r.ScopeType, r.ScopeId)).ToList());
        });

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            result = result.Where(m => m.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || m.Email.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        return result.ToList();
    }

    public async Task<IReadOnlyList<RoleDto>> ListRolesAsync(string language, CancellationToken ct = default)
    {
        var roles = await app.Roles.AsNoTracking().Include(r => r.Permissions).OrderBy(r => r.Code).ToListAsync(ct);
        return roles.Select(r => new RoleDto(r.Id, r.Code, r.Name.Get(language), r.IsOwner,
                r.IsOwner ? ["*"] : r.Permissions.Select(p => p.PermissionCode).Order(StringComparer.Ordinal).ToList()))
            .ToList();
    }

    public async Task<Guid> InviteAsync(InviteRequest request, CancellationToken ct = default)
    {
        if (!MailAddress.TryCreate(request.Email?.Trim(), out var address) || address.Address != request.Email!.Trim())
        {
            throw new DomainException("member.email", "Enter a valid email address.");
        }
        if (string.IsNullOrWhiteSpace(request.DisplayName) || request.DisplayName.Trim().Length > 200)
        {
            throw new DomainException("member.name", "The name is required (200 characters at most).");
        }
        if (request.Roles is not { Count: > 0 })
        {
            throw new DomainException("member.roles", "Give the person at least one role.");
        }

        var grants = Distinct(request.Roles);
        await EnsureCanGrantAsync(grants, P.OrganizationUserManage, ct);
        await EnsurePlacementAsync(request.DefaultBranchId, request.ManagerId, ct);
        var manage = Me.ScopeFor(P.OrganizationUserManage);
        if (!manage.All && !(request.DefaultBranchId is { } branchId && manage.Branches.Contains(branchId)))
        {
            throw new ForbiddenException("scope.forbidden", "Place the person in one of your branches.");
        }
        await EnsureSeatAsync(ct);

        var normalized = UserAccount.Normalize(request.Email);
        var account = await platform.UserAccounts.SingleOrDefaultAsync(a => a.NormalizedEmail == normalized, ct);
        if (account is not null && await app.OrganizationUsers.AnyAsync(m => m.UserAccountId == account.Id, ct))
        {
            throw new DomainException("member.exists", "This person is already a member or invited. Resend or enable them instead.");
        }
        if (account is null)
        {
            // No password and an unconfirmed email until they accept; the link proves the address.
            var language = await platform.Tenants.AsNoTracking().Where(t => t.Id == TenantId).Select(t => t.DefaultLanguage).SingleAsync(ct);
            account = new UserAccount(request.Email.Trim(), null, language);
            platform.UserAccounts.Add(account);
            await platform.SaveChangesAsync(ct);
        }

        var member = new OrganizationUser(account.Id, request.DisplayName);
        member.Place(request.DefaultBranchId, null, request.ManagerId);
        app.OrganizationUsers.Add(member);
        foreach (var grant in grants)
        {
            app.UserRoleAssignments.Add(new UserRoleAssignment(member.Id, grant.RoleId, grant.ScopeType, grant.ScopeId));
        }
        app.OutboxMessages.Add(InviteMessage(member.Id));
        await app.SaveChangesAsync(ct);
        return member.Id;
    }

    public async Task<bool> ResendInvitationAsync(Guid membershipId, CancellationToken ct = default)
    {
        var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.Id == membershipId, ct);
        if (member is null) return false;
        EnsureCovers(P.OrganizationUserManage, member);
        if (member.Status != MemberStatus.Invited)
        {
            throw new DomainException("member.not_invited", "Only pending invitations can be resent.");
        }
        app.OutboxMessages.Add(InviteMessage(member.Id)); // the email handler voids the older link
        await app.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ReplaceRolesAsync(Guid membershipId, IReadOnlyList<RoleGrant> roles, CancellationToken ct = default)
    {
        var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.Id == membershipId, ct);
        if (member is null) return false;
        EnsureCovers(P.OrganizationRoleManage, member);
        if (member.Status == MemberStatus.Disabled)
        {
            throw new DomainException("member.disabled", "Enable the member before changing their roles.");
        }

        var grants = Distinct(roles ?? []);
        var targetIsOwner = await IsOwnerAsync(member.Id, ct);
        if (grants.Count == 0 && !targetIsOwner)
        {
            throw new DomainException("member.roles", "Give the person at least one role.");
        }
        await EnsureCanGrantAsync(grants, P.OrganizationRoleManage, ct);

        // Owner assignments are left alone: ownership changes only through make-owner.
        var existing = await (
                from a in app.UserRoleAssignments
                join r in app.Roles on a.RoleId equals r.Id
                where a.OrganizationUserId == member.Id && !r.IsOwner
                select a)
            .ToListAsync(ct);
        var wanted = grants.ToHashSet();
        foreach (var assignment in existing.Where(a => !wanted.Contains(new RoleGrant(a.RoleId, a.ScopeType, a.ScopeId))))
        {
            app.UserRoleAssignments.Remove(assignment);
        }
        var kept = existing.Select(a => new RoleGrant(a.RoleId, a.ScopeType, a.ScopeId)).ToHashSet();
        foreach (var grant in grants.Where(g => !kept.Contains(g)))
        {
            app.UserRoleAssignments.Add(new UserRoleAssignment(member.Id, grant.RoleId, grant.ScopeType, grant.ScopeId));
        }

        member.PermissionsChanged();
        await app.SaveChangesAsync(ct);
        accessStore.Invalidate(TenantId, member.Id);
        return true;
    }

    public async Task<bool> DisableAsync(Guid membershipId, CancellationToken ct = default)
    {
        var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.Id == membershipId, ct);
        if (member is null) return false;
        EnsureCovers(P.OrganizationUserManage, member);
        if (member.Status == MemberStatus.Disabled) return true;

        if (await IsOwnerAsync(member.Id, ct))
        {
            await EnsureCallerIsOwnerAsync(ct);
            if (member.Status == MemberStatus.Active && await ActiveOwnerCountAsync(ct) <= 1)
            {
                throw new DomainException("member.last_owner", "An organization needs at least one active owner. Make someone else an owner first.");
            }
        }

        member.Disable();
        member.PermissionsChanged();
        await app.SaveChangesAsync(ct);
        accessStore.Invalidate(TenantId, member.Id);

        // Sessions and pending links in this organization only; the person keeps their other organizations.
        var now = clock.UtcNow;
        var tenantId = TenantId;
        await platform.RefreshTokens
            .Where(t => t.UserAccountId == member.UserAccountId && t.TenantId == tenantId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
        await platform.VerificationTokens
            .Where(t => t.UserAccountId == member.UserAccountId && t.TenantId == tenantId && t.Purpose == VerificationPurpose.Invite && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), ct);
        return true;
    }

    public async Task<bool> EnableAsync(Guid membershipId, CancellationToken ct = default)
    {
        var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.Id == membershipId, ct);
        if (member is null) return false;
        EnsureCovers(P.OrganizationUserManage, member);
        if (member.Status != MemberStatus.Disabled) return true;
        if (await IsOwnerAsync(member.Id, ct))
        {
            await EnsureCallerIsOwnerAsync(ct);
        }
        await EnsureSeatAsync(ct);

        if (member.JoinedAt is not null)
        {
            member.Activate();
        }
        else
        {
            // They never accepted: back to a pending invitation with a fresh link, so nobody joins without consent.
            member.Reinvite();
            app.OutboxMessages.Add(InviteMessage(member.Id));
        }
        member.PermissionsChanged();
        await app.SaveChangesAsync(ct);
        accessStore.Invalidate(TenantId, member.Id);
        return true;
    }

    public async Task<bool> MakeOwnerAsync(Guid membershipId, bool transfer, CancellationToken ct = default)
    {
        await EnsureCallerIsOwnerAsync(ct);
        var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.Id == membershipId, ct);
        if (member is null) return false;
        if (member.Id == Me.MembershipId)
        {
            throw new DomainException("member.already_owner", "You are already an owner.");
        }
        if (member.Status != MemberStatus.Active)
        {
            throw new DomainException("member.not_active", "Only an active member can become an owner.");
        }
        if (await IsOwnerAsync(member.Id, ct))
        {
            throw new DomainException("member.already_owner", "This member is already an owner.");
        }
        var mfa = await platform.UserAccounts.AsNoTracking().Where(a => a.Id == member.UserAccountId).Select(a => a.MfaEnabled).SingleAsync(ct);
        if (!mfa)
        {
            throw new DomainException("member.mfa_required", "Owners must use two-step sign-in. Ask them to turn it on first.");
        }

        var ownerRole = await app.Roles.Where(r => r.IsOwner).OrderBy(r => r.Code).FirstAsync(ct);
        app.UserRoleAssignments.Add(new UserRoleAssignment(member.Id, ownerRole.Id, ScopeType.Organization, null));
        member.PermissionsChanged();

        if (transfer)
        {
            var me = await app.OrganizationUsers.SingleAsync(m => m.Id == Me.MembershipId, ct);
            var myOwnership = await (
                    from a in app.UserRoleAssignments
                    join r in app.Roles on a.RoleId equals r.Id
                    where a.OrganizationUserId == me.Id && r.IsOwner
                    select a)
                .ToListAsync(ct);
            app.UserRoleAssignments.RemoveRange(myOwnership);
            me.PermissionsChanged();
        }

        await app.SaveChangesAsync(ct);
        accessStore.Invalidate(TenantId, member.Id);
        accessStore.Invalidate(TenantId, Me.MembershipId);
        return true;
    }

    // ---- rules ----

    private static List<RoleGrant> Distinct(IEnumerable<RoleGrant> grants) => grants.Distinct().ToList();

    private void EnsureCovers(string permission, OrganizationUser member)
    {
        var scope = Me.ScopeFor(permission);
        if (!scope.Covers(branchId: member.DefaultBranchId, ownerMembershipId: member.Id, me: Me.MembershipId))
        {
            throw new ForbiddenException("scope.forbidden", "This member is outside the branches you manage.");
        }
    }

    /// <summary>Roles exist, are not Owner, have valid scopes, and give nothing the caller does not hold (spec section 5).</summary>
    private async Task EnsureCanGrantAsync(IReadOnlyList<RoleGrant> grants, string managePermission, CancellationToken ct)
    {
        if (grants.Count == 0) return;

        var roleIds = grants.Select(g => g.RoleId).Distinct().ToList();
        var roles = await app.Roles.AsNoTracking().Include(r => r.Permissions).Where(r => roleIds.Contains(r.Id)).ToListAsync(ct);
        if (roles.Count != roleIds.Count)
        {
            throw new DomainException("member.role", "One of the roles does not exist.");
        }
        if (roles.Any(r => r.IsOwner))
        {
            throw new DomainException("member.owner_role", "The Owner role cannot be given here. Use \"Make owner\" instead.");
        }

        foreach (var grant in grants)
        {
            var exists = grant.ScopeType switch
            {
                ScopeType.Organization or ScopeType.Own => grant.ScopeId is null,
                ScopeType.Branch => grant.ScopeId is { } b && await app.Branches.AnyAsync(x => x.Id == b, ct),
                ScopeType.Department => grant.ScopeId is { } d && await app.Departments.AnyAsync(x => x.Id == d, ct),
                ScopeType.Warehouse => grant.ScopeId is { } w && await app.Warehouses.AnyAsync(x => x.Id == w, ct),
                _ => false,
            };
            if (!exists)
            {
                throw new DomainException("member.scope", "Each role needs a valid scope: a branch, department or store of this organization, or none for Organization and Own.");
            }
        }

        if (await IsOwnerAsync(Me.MembershipId, ct))
        {
            return; // owners hold every permission and the whole organization
        }

        var mine = await GrantedPermissionsAsync(Me.MembershipId, ct);
        var missing = roles.SelectMany(r => r.Permissions.Select(p => p.PermissionCode)).Where(code => !mine.Contains(code))
            .Distinct().Order(StringComparer.Ordinal).ToList();
        if (missing.Count > 0)
        {
            throw new ForbiddenException("member.escalation", $"You can only give permissions you have yourself. Missing: {string.Join(", ", missing)}.");
        }

        var scope = Me.ScopeFor(managePermission);
        if (!scope.All)
        {
            foreach (var grant in grants)
            {
                var within = grant.ScopeType switch
                {
                    ScopeType.Own => true,
                    ScopeType.Branch => scope.Branches.Contains(grant.ScopeId!.Value),
                    ScopeType.Department => scope.Departments.Contains(grant.ScopeId!.Value),
                    ScopeType.Warehouse => scope.Warehouses.Contains(grant.ScopeId!.Value),
                    _ => false,
                };
                if (!within)
                {
                    throw new ForbiddenException("member.escalation", "You can only give access within the branches you manage.");
                }
            }
        }
    }

    private async Task EnsurePlacementAsync(Guid? defaultBranchId, Guid? managerId, CancellationToken ct)
    {
        if (defaultBranchId is { } b && !await app.Branches.AnyAsync(x => x.Id == b, ct))
        {
            throw new DomainException("member.placement", "The default branch does not exist.");
        }
        if (managerId is { } m && !await app.OrganizationUsers.AnyAsync(x => x.Id == m && x.Status != MemberStatus.Disabled, ct))
        {
            throw new DomainException("member.placement", "The manager is not a member of this organization.");
        }
    }

    /// <summary>Invited and active members both count against the plan's Users limit.</summary>
    private async Task EnsureSeatAsync(CancellationToken ct)
    {
        var max = await limits.GetAsync(TenantId, PlatformCatalog.Limits.Users, ct);
        if (max is null) return;
        var used = await app.OrganizationUsers.CountAsync(m => m.Status == MemberStatus.Invited || m.Status == MemberStatus.Active, ct);
        if (used >= max)
        {
            throw new DomainException("plan.user_limit", $"Your plan allows {max} members, including pending invitations. Upgrade the plan or disable someone first.");
        }
    }

    private async Task EnsureCallerIsOwnerAsync(CancellationToken ct)
    {
        if (!await IsOwnerAsync(Me.MembershipId, ct))
        {
            throw new ForbiddenException("member.owner_only", "Only an owner can do this.");
        }
    }

    private Task<bool> IsOwnerAsync(Guid membershipId, CancellationToken ct) =>
        (from a in app.UserRoleAssignments
         join r in app.Roles on a.RoleId equals r.Id
         where a.OrganizationUserId == membershipId && r.IsOwner
         select a.Id).AnyAsync(ct);

    private Task<int> ActiveOwnerCountAsync(CancellationToken ct) =>
        (from a in app.UserRoleAssignments
         join r in app.Roles on a.RoleId equals r.Id
         join m in app.OrganizationUsers on a.OrganizationUserId equals m.Id
         where r.IsOwner && m.Status == MemberStatus.Active
         select m.Id).Distinct().CountAsync(ct);

    /// <summary>The permission codes the member's own (non-owner) roles grant, whatever modules are on.</summary>
    private async Task<HashSet<string>> GrantedPermissionsAsync(Guid membershipId, CancellationToken ct)
    {
        var codes = await (
                from a in app.UserRoleAssignments
                join p in app.Set<RolePermission>() on a.RoleId equals p.RoleId
                where a.OrganizationUserId == membershipId
                select p.PermissionCode)
            .ToListAsync(ct);
        return codes.ToHashSet(StringComparer.Ordinal);
    }

    private OutboxMessage InviteMessage(Guid membershipId) =>
        new(TenantId, MemberMessages.MemberInvited, JsonSerializer.Serialize(new { membershipId }, DomainEventsInterceptor.Json), clock.UtcNow);
}
