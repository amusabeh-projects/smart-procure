using SmartProcure.Domain.Common;

namespace SmartProcure.Application.Abstractions;

// Phase 3 spec section 5: invitations and membership. An invitation creates the membership straight away (Invited),
// with its roles and scopes, so nothing is copied when the person accepts.

public sealed record RoleGrant(Guid RoleId, ScopeType ScopeType, Guid? ScopeId);

public sealed record InviteRequest(string Email, string DisplayName, IReadOnlyList<RoleGrant> Roles, Guid? DefaultBranchId = null, Guid? ManagerId = null);

public sealed record MemberRole(Guid RoleId, string Code, string Name, ScopeType ScopeType, Guid? ScopeId);

public sealed record MemberDto(Guid Id, string DisplayName, string Email, MemberStatus Status, bool IsOwner, bool MfaEnabled,
    Guid? DefaultBranchId, Guid? ManagerId, IReadOnlyList<MemberRole> Roles);

public sealed record MemberFilter(MemberStatus? Status = null, string? Search = null, string Language = "en");

public sealed record RoleDto(Guid Id, string Code, string Name, bool IsOwner, IReadOnlyList<string> Permissions);

/// <summary>Members of the current organization. Every method runs as the signed-in member (ICurrentAccess).</summary>
public interface IMemberService
{
    Task<IReadOnlyList<MemberDto>> ListAsync(MemberFilter filter, CancellationToken ct = default);

    Task<IReadOnlyList<RoleDto>> ListRolesAsync(string language, CancellationToken ct = default);

    /// <returns>The new membership id.</returns>
    Task<Guid> InviteAsync(InviteRequest request, CancellationToken ct = default);

    /// <returns>False when there is no such membership.</returns>
    Task<bool> ResendInvitationAsync(Guid membershipId, CancellationToken ct = default);

    Task<bool> ReplaceRolesAsync(Guid membershipId, IReadOnlyList<RoleGrant> roles, CancellationToken ct = default);

    /// <summary>Disables a member, or revokes an invitation. Revokes their sessions in this organization only.</summary>
    Task<bool> DisableAsync(Guid membershipId, CancellationToken ct = default);

    /// <summary>Active again if they had accepted; otherwise Invited with a fresh link.</summary>
    Task<bool> EnableAsync(Guid membershipId, CancellationToken ct = default);

    /// <summary>Owner only. The new owner must have MFA on. With <paramref name="transfer"/> the caller stops being an owner.</summary>
    Task<bool> MakeOwnerAsync(Guid membershipId, bool transfer, CancellationToken ct = default);
}

public sealed record InvitationInfo(string OrganizationName, string Email, bool HasAccount);

public sealed record AcceptInvitation(string? DisplayName, string? Password);

/// <summary>The invitee's side (anonymous, with the link's token).</summary>
public interface IInvitationService
{
    /// <returns>Null when the link is invalid, used, expired or revoked.</returns>
    Task<InvitationInfo?> GetAsync(string token, CancellationToken ct = default);

    /// <summary>
    /// Joins the organization. A new person sets a name and password; someone who already has a password must be
    /// signed in as the invited account.
    /// </summary>
    /// <returns>The organization's tenant id.</returns>
    /// <exception cref="DomainException">invite.invalid, invite.sign_in_required, invite.wrong_account, auth.weak_password</exception>
    Task<Guid> AcceptAsync(string token, Guid? signedInAccountId, AcceptInvitation request, CancellationToken ct = default);
}

/// <summary>Outbox message types for membership emails. Payloads carry ids only.</summary>
public static class MemberMessages
{
    public const string MemberInvited = "MemberInvited";
}
