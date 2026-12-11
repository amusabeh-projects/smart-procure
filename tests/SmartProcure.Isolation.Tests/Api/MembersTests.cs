using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using static SmartProcure.Isolation.Tests.Api.Scenario;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 6 (spec section 5): invitations, roles, disable/enable, ownership, the plan's user limit.
// Every test registers its own organization (FreeTrial: 5 users, Restaurant template roles).

[Collection(SqlServerCollection.Name)]
public sealed class MembersTests(SqlServerFixture db) : IAsyncLifetime
{
    private ApiFactory _api = null!;
    private Scenario _s = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory(db);
        _s = new Scenario(_api, db);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task An_invited_person_sets_a_password_and_joins()
    {
        var owner = await _s.RegisterOwnerAsync();
        var invitation = await _s.InviteAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "REQUESTER"));

        var mail = _api.Emails.To(invitation.Email).Last();
        Assert.Equal($"{owner.OrganizationName} invited you to SmartProcure", mail.Subject);

        var browser = _api.Client();
        var preview = await (await PreviewAsync(browser, invitation.Token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(owner.OrganizationName, preview.GetProperty("organizationName").GetString());
        Assert.Equal(invitation.Email, preview.GetProperty("email").GetString());
        Assert.False(preview.GetProperty("hasAccount").GetBoolean());

        var weak = await AcceptAsync(browser, invitation.Token, password: "1234567890");
        Assert.Equal("auth.weak_password", await CodeAsync(weak));
        var accepted = await AcceptAsync(browser, invitation.Token, displayName: "Huda");
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(owner.TenantId, (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tenantId").GetGuid());

        var again = await AcceptAsync(_api.Client(), invitation.Token);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode); // a link works once
        Assert.Equal("invite.invalid", await CodeAsync(again));

        await SignInAsAsync(browser, invitation.Email);
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync("/api/v1/members")).StatusCode); // requesters cannot list members

        var member = await MemberAsync(owner.Client, invitation.MemberId);
        Assert.Equal("Active", member.GetProperty("status").GetString());
        Assert.Equal("Huda", member.GetProperty("displayName").GetString());
        Assert.Equal("REQUESTER", Assert.Single(member.GetProperty("roles").EnumerateArray()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Someone_with_an_account_accepts_only_when_signed_in_as_the_invited_email()
    {
        var owner = await _s.RegisterOwnerAsync();
        var email = await _s.AccountAsync();
        var invitation = await _s.InviteAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "REQUESTER"), email);

        var anonymous = _api.Client();
        Assert.True((await (await PreviewAsync(anonymous, invitation.Token)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hasAccount").GetBoolean());
        var notSignedIn = await AcceptAsync(anonymous, invitation.Token, password: null);
        Assert.Equal(HttpStatusCode.Unauthorized, notSignedIn.StatusCode);
        Assert.Equal("invite.sign_in_required", await CodeAsync(notSignedIn));

        var stranger = _api.Client();
        await SignInAsAsync(stranger, await _s.AccountAsync());
        var wrong = await AcceptAsync(stranger, invitation.Token, password: null);
        Assert.Equal(HttpStatusCode.Forbidden, wrong.StatusCode);
        Assert.Equal("invite.wrong_account", await CodeAsync(wrong));

        var invitee = _api.Client();
        await SignInAsAsync(invitee, email); // no organization yet
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(invitee, invitation.Token, password: null)).StatusCode);
        var switched = await invitee.PostAsJsonAsync("/api/v1/auth/switch-tenant", new { tenantId = owner.TenantId });
        Assert.Equal(HttpStatusCode.OK, switched.StatusCode);
    }

    [Fact]
    public async Task Pending_invitations_count_against_the_plan_and_a_revoked_link_stops_working()
    {
        var owner = await _s.RegisterOwnerAsync(); // 1 of 5
        var requester = await _s.RoleIdAsync(owner.Client, "REQUESTER");
        var invitations = new List<Invitation>();
        for (var i = 0; i < 4; i++) invitations.Add(await _s.InviteAsync(owner.Client, requester));

        var sixth = await _s.PostInviteAsync(owner.Client, $"extra-{Guid.NewGuid():N}@example.com", requester);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sixth.StatusCode);
        Assert.Equal("plan.user_limit", await CodeAsync(sixth));

        // Revoking an invitation frees the seat and kills its link.
        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.PostAsync($"/api/v1/members/{invitations[0].MemberId}/disable", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(_api.Client(), invitations[0].Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _s.PostInviteAsync(owner.Client, $"extra-{Guid.NewGuid():N}@example.com", requester)).StatusCode);

        // Enabling someone who never accepted needs a seat too, and makes them invited again, not a member.
        var full = await owner.Client.PostAsync($"/api/v1/members/{invitations[0].MemberId}/enable", null);
        Assert.Equal("plan.user_limit", await CodeAsync(full));
    }

    [Fact]
    public async Task Resending_an_invitation_leaves_one_live_link()
    {
        var owner = await _s.RegisterOwnerAsync();
        var invitation = await _s.InviteAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "REQUESTER"));

        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.PostAsync($"/api/v1/members/invitations/{invitation.MemberId}/resend", null)).StatusCode);
        var fresh = await _s.LatestInviteTokenAsync(invitation.Email);
        Assert.NotEqual(invitation.Token, fresh);

        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(_api.Client(), invitation.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PreviewAsync(_api.Client(), fresh)).StatusCode);
    }

    [Fact]
    public async Task Nobody_gives_more_than_they_hold_and_only_owners_touch_owners()
    {
        var owner = await _s.RegisterOwnerAsync();
        var (admin, _) = await _s.JoinedMemberAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "ADMIN"));

        // ADMIN holds Organization.*, Catalog.*, Suppliers.* but no Inventory or request permissions.
        var storekeeper = await _s.PostInviteAsync(admin, $"x-{Guid.NewGuid():N}@example.com", await _s.RoleIdAsync(admin, "STOREKEEPER"));
        Assert.Equal(HttpStatusCode.Forbidden, storekeeper.StatusCode);
        Assert.Equal("member.escalation", await CodeAsync(storekeeper));
        Assert.Equal(HttpStatusCode.Created,
            (await _s.PostInviteAsync(admin, $"x-{Guid.NewGuid():N}@example.com", await _s.RoleIdAsync(admin, "ADMIN"))).StatusCode);

        var ownerRole = await _s.PostInviteAsync(owner.Client, $"x-{Guid.NewGuid():N}@example.com", await _s.RoleIdAsync(owner.Client, "OWNER"));
        Assert.Equal("member.owner_role", await CodeAsync(ownerRole));

        var ownerId = await OwnerMemberIdAsync(owner);
        var disableOwner = await admin.PostAsync($"/api/v1/members/{ownerId}/disable", null);
        Assert.Equal(HttpStatusCode.Forbidden, disableOwner.StatusCode);
        Assert.Equal("member.owner_only", await CodeAsync(disableOwner));

        var lastOwner = await owner.Client.PostAsync($"/api/v1/members/{ownerId}/disable", null);
        Assert.Equal("member.last_owner", await CodeAsync(lastOwner));
    }

    [Fact]
    public async Task A_role_change_reaches_the_member_on_their_next_request()
    {
        var owner = await _s.RegisterOwnerAsync();
        var (member, invitation) = await _s.JoinedMemberAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "REQUESTER"));
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync("/api/v1/members")).StatusCode);

        var admin = await _s.RoleIdAsync(owner.Client, "ADMIN");
        var changed = await owner.Client.PutAsJsonAsync($"/api/v1/members/{invitation.MemberId}/roles",
            new { roles = new[] { new { roleId = admin, scopeType = "Organization", scopeId = (Guid?)null } } });
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);

        var stale = await member.GetAsync("/api/v1/members");
        Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
        Assert.Equal("auth.permissions_changed", await CodeAsync(stale));
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(member)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await member.GetAsync("/api/v1/members")).StatusCode);
    }

    [Fact]
    public async Task Disabling_ends_access_to_this_organization_and_enabling_restores_it()
    {
        var owner = await _s.RegisterOwnerAsync();
        var (member, invitation) = await _s.JoinedMemberAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "REQUESTER"));

        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.PostAsync($"/api/v1/members/{invitation.MemberId}/disable", null)).StatusCode);
        var refused = await member.GetAsync("/api/v1/me/permissions");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("auth.no_membership", await CodeAsync(refused));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(member)).StatusCode); // their session here was revoked

        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.PostAsync($"/api/v1/members/{invitation.MemberId}/enable", null)).StatusCode);
        Assert.Equal("Active", (await MemberAsync(owner.Client, invitation.MemberId)).GetProperty("status").GetString()); // they had joined
        var again = _api.Client();
        await SignInAsAsync(again, invitation.Email);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/v1/me/permissions")).StatusCode);
    }

    [Fact]
    public async Task Ownership_moves_only_to_a_member_with_two_step_sign_in()
    {
        var owner = await _s.RegisterOwnerAsync();
        var (member, invitation) = await _s.JoinedMemberAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "ADMIN"));

        var noMfa = await owner.Client.PostAsJsonAsync($"/api/v1/members/{invitation.MemberId}/make-owner", new { transfer = true });
        Assert.Equal("member.mfa_required", await CodeAsync(noMfa));
        var notOwner = await member.PostAsJsonAsync($"/api/v1/members/{await OwnerMemberIdAsync(owner)}/make-owner", new { transfer = false });
        Assert.Equal("member.owner_only", await CodeAsync(notOwner));

        var setup = await (await member.PostAsJsonAsync("/api/v1/auth/mfa/setup", new { })).Content.ReadFromJsonAsync<JsonElement>();
        var secret = Totp.FromBase32(setup.GetProperty("secret").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await member.PostAsJsonAsync("/api/v1/auth/mfa/enable", new { code = Code(secret) })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await owner.Client.PostAsJsonAsync($"/api/v1/members/{invitation.MemberId}/make-owner", new { transfer = true })).StatusCode);

        await using var app = db.NewAppContext(owner.TenantId);
        var owners = await (from a in app.UserRoleAssignments
                            join r in app.Roles on a.RoleId equals r.Id
                            where r.IsOwner
                            select a.OrganizationUserId).ToListAsync();
        Assert.Equal(new[] { invitation.MemberId }, owners); // the old owner stepped down
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.Client.GetAsync("/api/v1/members")).StatusCode); // pv changed
    }

    private async Task<Guid> OwnerMemberIdAsync(Owner owner)
    {
        var members = await owner.Client.GetFromJsonAsync<List<JsonElement>>("/api/v1/members");
        return members!.Single(m => m.GetProperty("email").GetString() == owner.Email).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> MemberAsync(HttpClient client, Guid id)
    {
        var members = await client.GetFromJsonAsync<List<JsonElement>>("/api/v1/members");
        return members!.Single(m => m.GetProperty("id").GetGuid() == id);
    }
}
