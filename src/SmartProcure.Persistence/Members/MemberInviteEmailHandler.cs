using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;

namespace SmartProcure.Persistence.Members;

/// <summary>
/// Sends the invitation email. Runs with the message's tenant set. Creates the 7-day link at sending time and voids
/// older links for the same person and organization, so resending (or a retried message) leaves one live link.
/// </summary>
public sealed class MemberInviteEmailHandler(AppDbContext app, PlatformDbContext platform, ITenantContext tenant, IEmailSender sender,
    IAccountEmailTemplates templates, IClock clock, IConfiguration configuration) : IOutboxHandler
{
    public bool CanHandle(string type) => type == MemberMessages.MemberInvited;

    public async Task HandleAsync(OutboxEnvelope message, CancellationToken ct)
    {
        var membershipId = JsonDocument.Parse(message.Payload).RootElement.GetProperty("membershipId").GetGuid();
        var tenantId = tenant.RequiredTenantId;
        var member = await app.OrganizationUsers.AsNoTracking().SingleOrDefaultAsync(m => m.Id == membershipId, ct);
        if (member is null || member.Status != MemberStatus.Invited) return; // accepted or revoked meanwhile

        var account = await platform.UserAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == member.UserAccountId, ct);
        var organization = await platform.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.Name).SingleOrDefaultAsync(ct);
        if (account is null || organization is null) return;

        var now = clock.UtcNow;
        foreach (var older in await platform.VerificationTokens
                     .Where(t => t.UserAccountId == account.Id && t.TenantId == tenantId && t.Purpose == VerificationPurpose.Invite && t.UsedAt == null)
                     .ToListAsync(ct))
        {
            older.Void(now);
        }
        var raw = TokenHash.NewToken();
        platform.VerificationTokens.Add(new VerificationToken(account.Id, VerificationPurpose.Invite, TokenHash.Of(raw), now,
            now + VerificationToken.InviteLifetime, tenantId));
        await platform.SaveChangesAsync(ct);

        var baseUrl = (configuration["App:PublicUrl"] ?? "http://localhost:4200").TrimEnd('/');
        var link = $"{baseUrl}/accept-invite?token={Uri.EscapeDataString(raw)}";
        await sender.SendAsync(templates.Render(AccountEmail.Invite, account.PreferredLanguage, account.Email, link, organization), ct);
    }
}
