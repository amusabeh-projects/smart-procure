using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Platform;

namespace SmartProcure.Persistence.Members;

/// <summary>
/// The invitee's side of an invitation (spec section 5). The token is a platform row; the membership is a tenant row,
/// changed in a child scope with the invitation's tenant set (the request may carry another organization's token).
/// </summary>
public sealed class InvitationService(PlatformDbContext platform, IServiceScopeFactory scopes, IPasswordHasher hasher, IClock clock)
    : IInvitationService
{
    public async Task<InvitationInfo?> GetAsync(string token, CancellationToken ct = default)
    {
        var found = await FindAsync(token, ct);
        if (found is null) return null;
        var (_, account, tenant) = found.Value;
        var pending = await InTenantAsync(tenant, async app =>
            await app.OrganizationUsers.AnyAsync(m => m.UserAccountId == account.Id && m.Status == MemberStatus.Invited, ct));
        return pending ? new InvitationInfo(tenant.Name, account.Email, account.HasPassword) : null;
    }

    public async Task<Guid> AcceptAsync(string token, Guid? signedInAccountId, AcceptInvitation request, CancellationToken ct = default)
    {
        var found = await FindAsync(token, ct);
        if (found is null) throw Invalid();
        var (link, account, tenant) = found.Value;

        if (account.HasPassword)
        {
            // An existing account proves itself by signing in; the signed-in email must be the invited one.
            if (signedInAccountId is null)
            {
                throw new DomainException("invite.sign_in_required", $"Sign in as {account.Email} to accept this invitation.");
            }
            if (signedInAccountId != account.Id)
            {
                throw new DomainException("invite.wrong_account", $"This invitation is for {account.Email}. Sign in with that email to accept it.");
            }
        }
        else if (PasswordPolicy.Problem(request.Password) is { } problem)
        {
            throw new DomainException("auth.weak_password", problem);
        }

        var now = clock.UtcNow;
        var joined = await InTenantAsync(tenant, async app =>
        {
            var member = await app.OrganizationUsers.SingleOrDefaultAsync(m => m.UserAccountId == account.Id, ct);
            if (member is null || member.Status == MemberStatus.Disabled) return false; // revoked meanwhile
            member.Join(now);
            if (!string.IsNullOrWhiteSpace(request.DisplayName))
            {
                member.Rename(request.DisplayName);
            }
            await app.SaveChangesAsync(ct);
            return true;
        });

        if (!joined)
        {
            link.Void(now);
            await platform.SaveChangesAsync(ct);
            throw Invalid();
        }

        if (!account.HasPassword)
        {
            account.ChangePassword(hasher.Hash(request.Password!));
        }
        account.ConfirmEmail(); // the link proved the address
        link.Use(VerificationPurpose.Invite, now);
        await platform.SaveChangesAsync(ct);
        return tenant.Id;
    }

    private async Task<(VerificationToken Link, UserAccount Account, Tenant Tenant)?> FindAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var hash = TokenHash.Of(token);
        var now = clock.UtcNow;
        var link = await platform.VerificationTokens.SingleOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == VerificationPurpose.Invite, ct);
        if (link is null || link.UsedAt is not null || link.ExpiresAt <= now || link.TenantId is not { } tenantId) return null;

        var tenant = await platform.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.Id == tenantId, ct);
        var account = await platform.UserAccounts.SingleOrDefaultAsync(a => a.Id == link.UserAccountId, ct);
        if (tenant is null || tenant.State == TenantState.Suspended || account is null) return null;
        return (link, account, tenant);
    }

    private async Task<T> InTenantAsync<T>(Tenant tenant, Func<AppDbContext, Task<T>> work)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetTenant(tenant.Id, tenant.State);
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static DomainException Invalid() => new("invite.invalid", "This invitation link is invalid, used or expired. Ask for a new one.");
}
