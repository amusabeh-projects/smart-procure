using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using SmartProcure.API.Authorization;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;
using P = SmartProcure.Domain.Platform.PlatformCatalog.Permissions;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 5 (spec section 6): permissions, module and plan gating, data scopes, tenant states, pv, /me,
// isolation tests 4 and 16, and "every endpoint declares its access" read from the endpoint metadata.
// Each test builds its own organization, so changing its state or modules cannot disturb Alpha and Beta.

[Collection(SqlServerCollection.Name)]
public sealed class AuthorizationTests(SqlServerFixture db) : IAsyncLifetime
{
    private const string Password = "correct horse battery";
    private ApiFactory _api = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory(db);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public void Every_endpoint_declares_exactly_one_access_level()
    {
        _ = _api.Client(); // builds the host
        var endpoints = _api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();
        Assert.NotEmpty(endpoints);

        var wrong = endpoints
            .Select(e => (Route: $"{string.Join(",", e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])} {e.RoutePattern.RawText}",
                Levels: new object?[]
                {
                    e.Metadata.GetMetadata<IAllowAnonymous>(),
                    e.Metadata.GetMetadata<AccountEndpoint>(),
                    e.Metadata.GetMetadata<MemberEndpoint>(),
                    e.Metadata.GetMetadata<RequiredPermission>(),
                }.Count(m => m is not null)))
            .Where(e => e.Levels != 1)
            .Select(e => $"{e.Route} declares {e.Levels} access levels")
            .ToList();
        Assert.Empty(wrong);
    }

    [Fact]
    public async Task A_permission_is_needed_and_the_refusal_says_why()
    {
        var org = await NewOrganizationAsync("MAIN");
        var nobody = await SignedInAsync(await AddMemberAsync(org.TenantId, []));
        var viewer = await SignedInAsync(await AddMemberAsync(org.TenantId, [P.OrganizationBranchView]));

        var refused = await nobody.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("auth.forbidden", await CodeAsync(refused));

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync("/api/v1/branches")).StatusCode);
        var create = await viewer.PostAsJsonAsync("/api/v1/branches", new { code = "NEW", nameEn = "New" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal("auth.forbidden", await CodeAsync(create));
    }

    [Fact]
    public async Task A_module_grants_nothing_unless_it_is_switched_on_and_in_the_plan()
    {
        var org = await NewOrganizationAsync("MAIN");
        var client = await SignedInAsync(await AddMemberAsync(org.TenantId, [P.OrganizationBranchView, P.ProcurementRequestView]));

        // Core modules are always on; Procurement is neither switched on nor in a plan yet.
        var mine = await PermissionsAsync(client);
        Assert.Contains(P.OrganizationBranchView, mine.Permissions);
        Assert.DoesNotContain(P.ProcurementRequestView, mine.Permissions);
        Assert.DoesNotContain("Procurement", mine.Modules);

        await using (var app = db.NewAppContext(org.TenantId))
        {
            app.TenantModules.Add(new TenantModule("Procurement", isEnabled: true));
            await app.SaveChangesAsync();
        }
        InvalidateTenant(org.TenantId);
        Assert.DoesNotContain(P.ProcurementRequestView, (await PermissionsAsync(client)).Permissions); // on, but not in the plan

        await using (var platform = db.NewPlatformContext())
        {
            var basic = await platform.SubscriptionPlans.SingleAsync(p => p.Code == "Basic");
            platform.Subscriptions.Add(new Subscription(org.TenantId, basic.Id, DateTime.UtcNow, DateTime.UtcNow.AddDays(30)));
            await platform.SaveChangesAsync();
        }
        InvalidateTenant(org.TenantId);
        Assert.Contains(P.ProcurementRequestView, (await PermissionsAsync(client)).Permissions); // on and in the plan

        await using (var app = db.NewAppContext(org.TenantId))
        {
            (await app.TenantModules.SingleAsync(m => m.ModuleCode == "Procurement")).Disable();
            await app.SaveChangesAsync();
        }
        InvalidateTenant(org.TenantId);
        Assert.DoesNotContain(P.ProcurementRequestView, (await PermissionsAsync(client)).Permissions); // switched off again
    }

    [Fact] // isolation test 16
    public async Task A_branch_manager_works_only_on_the_branches_in_scope()
    {
        var org = await NewOrganizationAsync("B1", "B2");
        var b1 = org.Branches["B1"];
        var b2 = org.Branches["B2"];
        var manager = await SignedInAsync(await AddMemberAsync(org.TenantId, [P.OrganizationBranchView, P.OrganizationBranchManage], ScopeType.Branch, b1));

        var listed = await manager.GetFromJsonAsync<List<JsonElement>>("/api/v1/branches");
        Assert.Equal(new[] { b1 }, listed!.Select(b => b.GetProperty("id").GetGuid()));

        Assert.Equal(HttpStatusCode.NoContent, (await RenameAsync(manager, b1)).StatusCode);
        var outside = await RenameAsync(manager, b2);
        Assert.Equal(HttpStatusCode.Forbidden, outside.StatusCode);
        Assert.Equal("scope.forbidden", await CodeAsync(outside));
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(manager, db.BetaBranchId)).StatusCode); // another tenant: 404, never 403
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(manager, Guid.NewGuid())).StatusCode);

        var create = await manager.PostAsJsonAsync("/api/v1/branches", new { code = "B3", nameEn = "Third" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode); // adding branches needs the whole organization
        Assert.Equal("scope.forbidden", await CodeAsync(create));

        await using var app = db.NewAppContext(org.TenantId);
        Assert.Equal("B2", (await app.Branches.AsNoTracking().SingleAsync(b => b.Id == b2)).Name.Get("en"));

        var scope = (await PermissionsAsync(manager)).Scopes[P.OrganizationBranchManage];
        Assert.False(scope.GetProperty("all").GetBoolean());
        Assert.Equal(new[] { b1 }, scope.GetProperty("branches").EnumerateArray().Select(e => e.GetGuid()));
    }

    [Fact]
    public async Task A_token_from_before_a_permission_change_is_refused_until_refreshed()
    {
        var org = await NewOrganizationAsync("MAIN");
        var member = await AddMemberAsync(org.TenantId, [P.OrganizationBranchView]);
        var client = await SignedInAsync(member);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/branches")).StatusCode);

        await using (var app = db.NewAppContext(org.TenantId))
        {
            (await app.OrganizationUsers.SingleAsync(m => m.Id == member.MemberId)).PermissionsChanged();
            await app.SaveChangesAsync();
        }
        Invalidate(org.TenantId, member.MemberId); // what step 6's role changes do

        var stale = await client.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
        Assert.Equal("auth.permissions_changed", await CodeAsync(stale));
        Assert.Contains("permissions_changed", stale.Headers.WwwAuthenticate.ToString());

        var refreshed = await RefreshAsync(client);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await AccessTokenAsync(refreshed));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/branches")).StatusCode);
    }

    [Fact]
    public async Task A_read_only_organization_refuses_writes_and_a_suspended_one_keeps_only_account_endpoints()
    {
        var org = await NewOrganizationAsync("MAIN");
        var client = await SignedInAsync(await AddMemberAsync(org.TenantId, [P.OrganizationBranchView, P.OrganizationBranchManage]));

        await SetStateAsync(org.TenantId, TenantState.ReadOnly);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/branches")).StatusCode);
        var write = await client.PostAsJsonAsync("/api/v1/branches", new { code = "NEW", nameEn = "New" });
        Assert.Equal(HttpStatusCode.Locked, write.StatusCode);
        Assert.Equal("tenant.read_only", await CodeAsync(write));
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync("/api/v1/me", new { preferredLanguage = "ar" })).StatusCode);

        await SetStateAsync(org.TenantId, TenantState.Suspended);
        var read = await client.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal("tenant.suspended", await CodeAsync(read));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/me/permissions")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/sessions")).StatusCode);
        Assert.True((await SignOutAsync(client)).IsSuccessStatusCode);
    }

    [Fact] // isolation test 4, disabled membership
    public async Task A_disabled_membership_can_neither_be_switched_to_nor_used()
    {
        var active = await NewOrganizationAsync("MAIN");
        var other = await NewOrganizationAsync("MAIN");
        var member = await AddMemberAsync(active.TenantId, [P.OrganizationBranchView]);
        var elsewhere = await AddMemberAsync(other.TenantId, [P.OrganizationBranchView], email: member.Email);
        await SetMemberStatusAsync(other.TenantId, elsewhere.MemberId, disable: true);

        var client = await SignedInAsync(member); // the only active membership
        var switched = await client.PostAsJsonAsync("/api/v1/auth/switch-tenant", new { tenantId = other.TenantId });
        Assert.Equal(HttpStatusCode.Forbidden, switched.StatusCode);

        // Disabled while signed in: the next request is refused.
        await SetMemberStatusAsync(active.TenantId, member.MemberId, disable: true);
        Invalidate(active.TenantId, member.MemberId);
        var refused = await client.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("auth.no_membership", await CodeAsync(refused));
    }

    [Fact]
    public async Task Without_an_organization_only_account_endpoints_work()
    {
        var email = await NewAccountAsync();
        var client = _api.Client();
        var token = await AccessTokenAsync(await SignInAsync(client, email));
        Assert.Null(new JsonWebToken(token).Claims.FirstOrDefault(c => c.Type == "tid"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var branches = await client.GetAsync("/api/v1/branches");
        Assert.Equal(HttpStatusCode.Forbidden, branches.StatusCode);
        Assert.Equal("auth.tenant_required", await CodeAsync(branches));

        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");
        Assert.Equal(email, me.GetProperty("account").GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("organization").ValueKind);
        Assert.Equal(0, me.GetProperty("memberships").GetArrayLength());
    }

    [Fact]
    public async Task Me_shows_the_account_the_organization_and_the_switcher_and_saves_changes()
    {
        var first = await NewOrganizationAsync("MAIN");
        var second = await NewOrganizationAsync("MAIN");
        var member = await AddMemberAsync(first.TenantId, [P.OrganizationBranchView]);
        await AddMemberAsync(second.TenantId, [P.OrganizationBranchView], email: member.Email); // sign-in may pick either
        var client = await SignedInAsync(member);
        var tid = Guid.Parse(new JsonWebToken(client.DefaultRequestHeaders.Authorization!.Parameter).Claims.Single(c => c.Type == "tid").Value);

        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");
        Assert.Equal(tid, me.GetProperty("organization").GetProperty("tenantId").GetGuid());
        var memberships = me.GetProperty("memberships").EnumerateArray().ToList();
        Assert.Equal(2, memberships.Count);
        Assert.Single(memberships, m => m.GetProperty("isCurrent").GetBoolean());

        var bad = await client.PatchAsJsonAsync("/api/v1/me", new { preferredLanguage = "fr" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        Assert.Equal("me.language", await CodeAsync(bad));
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsJsonAsync("/api/v1/me", new { displayName = "Sara Al-Qahtani", preferredLanguage = "ar" })).StatusCode);

        me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");
        Assert.Equal("ar", me.GetProperty("account").GetProperty("preferredLanguage").GetString());
        Assert.Equal("Sara Al-Qahtani", me.GetProperty("organization").GetProperty("displayName").GetString());
        Assert.Single(me.GetProperty("memberships").EnumerateArray(), m => m.GetProperty("displayName").GetString() == "Sara Al-Qahtani"); // per organization

        var mine = await PermissionsAsync(client);
        Assert.Equal(new[] { P.OrganizationBranchView }, mine.Permissions);
        Assert.Equal(1, mine.Pv);
    }

    // ---- helpers ----

    private sealed record Org(Guid TenantId, Dictionary<string, Guid> Branches);

    private sealed record Member(string Email, Guid MemberId);

    private sealed record Mine(int Pv, List<string> Permissions, Dictionary<string, JsonElement> Scopes, List<string> Modules);

    private async Task<Org> NewOrganizationAsync(params string[] branchCodes)
    {
        var slug = $"org-{Guid.NewGuid():N}"[..24];
        var tenant = new Tenant($"Org {slug}", slug, "SAR", "en", "Asia/Riyadh", null);
        await using (var platform = db.NewPlatformContext())
        {
            platform.Tenants.Add(tenant);
            await platform.SaveChangesAsync();
        }
        var branches = new Dictionary<string, Guid>();
        await using var app = db.NewAppContext(tenant.Id);
        foreach (var code in branchCodes)
        {
            var branch = new Branch(code, TranslatedText.Of("en", code));
            app.Branches.Add(branch);
            branches[code] = branch.Id;
        }
        await app.SaveChangesAsync();
        return new Org(tenant.Id, branches);
    }

    private async Task<string> NewAccountAsync()
    {
        var email = $"member-{Guid.NewGuid():N}@example.com";
        var account = new UserAccount(email, _api.Services.GetRequiredService<IPasswordHasher>().Hash(Password), "en");
        account.ConfirmEmail();
        await using var platform = db.NewPlatformContext();
        platform.UserAccounts.Add(account);
        await platform.SaveChangesAsync();
        return email;
    }

    private async Task<Member> AddMemberAsync(Guid tenantId, string[] permissions, ScopeType scope = ScopeType.Organization, Guid? scopeId = null,
        string? email = null)
    {
        email ??= await NewAccountAsync();
        Guid accountId;
        await using (var platform = db.NewPlatformContext())
        {
            accountId = await platform.UserAccounts.Where(a => a.NormalizedEmail == UserAccount.Normalize(email)).Select(a => a.Id).SingleAsync();
        }

        await using var app = db.NewAppContext(tenantId);
        var member = new OrganizationUser(accountId, "Member");
        member.Activate();
        app.OrganizationUsers.Add(member);
        if (permissions.Length > 0)
        {
            var role = new Role($"R{Guid.NewGuid():N}"[..20], TranslatedText.Of("en", "Role"), isSystem: false);
            foreach (var permission in permissions) role.Grant(permission);
            app.Roles.Add(role);
            app.UserRoleAssignments.Add(new UserRoleAssignment(member.Id, role.Id, scope, scopeId));
        }
        await app.SaveChangesAsync();
        return new Member(email, member.Id);
    }

    private async Task<HttpClient> SignedInAsync(Member member)
    {
        var client = _api.Client();
        var response = await SignInAsync(client, member.Email);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await AccessTokenAsync(response));
        return client;
    }

    private async Task SetStateAsync(Guid tenantId, TenantState state)
    {
        await AdminSqlAsync("UPDATE platform.Tenants SET State = @value WHERE Id = @id;", tenantId, (byte)state);
        await using var scope = _api.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantDirectory>().Invalidate(tenantId);
    }

    private async Task SetMemberStatusAsync(Guid tenantId, Guid memberId, bool disable)
    {
        await using var app = db.NewAppContext(tenantId);
        var member = await app.OrganizationUsers.SingleAsync(m => m.Id == memberId);
        if (disable) member.Disable(); else member.Activate();
        await app.SaveChangesAsync();
    }

    private async Task AdminSqlAsync(string sql, Guid id, object value)
    {
        await using var connection = new SqlConnection(db.AdminConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@value", value);
        await command.ExecuteNonQueryAsync();
    }

    private void Invalidate(Guid tenantId, Guid memberId) => WithStore(store => store.Invalidate(tenantId, memberId));

    private void InvalidateTenant(Guid tenantId) => WithStore(store => store.InvalidateTenant(tenantId));

    private void WithStore(Action<IMemberAccessStore> action)
    {
        using var scope = _api.Services.CreateScope();
        action(scope.ServiceProvider.GetRequiredService<IMemberAccessStore>());
    }

    private static async Task<Mine> PermissionsAsync(HttpClient client)
    {
        var json = await client.GetFromJsonAsync<JsonElement>("/api/v1/me/permissions");
        return new Mine(
            json.GetProperty("pv").GetInt32(),
            json.GetProperty("permissions").EnumerateArray().Select(e => e.GetString()!).ToList(),
            json.GetProperty("scopes").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone()),
            json.GetProperty("modules").EnumerateArray().Select(e => e.GetString()!).ToList());
    }

    private static Task<HttpResponseMessage> RenameAsync(HttpClient client, Guid branchId) =>
        client.PatchAsJsonAsync($"/api/v1/branches/{branchId}", new { nameEn = "Renamed" });

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/v1/auth/sign-in", new { email, password = Password });

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client) => CookieCallAsync(client, "/api/v1/auth/refresh");

    private static Task<HttpResponseMessage> SignOutAsync(HttpClient client) => CookieCallAsync(client, "/api/v1/auth/sign-out");

    private static Task<HttpResponseMessage> CookieCallAsync(HttpClient client, string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return client.SendAsync(request);
    }

    private static async Task<string> AccessTokenAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
}
