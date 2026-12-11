using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static SmartProcure.Isolation.Tests.Api.Scenario;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 6 (spec section 4): the five-step setup wizard on a freshly registered FreeTrial organization.

[Collection(SqlServerCollection.Name)]
public sealed class OnboardingTests(SqlServerFixture db) : IAsyncLifetime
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
    public async Task The_wizard_starts_from_the_template_and_saves_every_step()
    {
        var owner = await _s.RegisterOwnerAsync();
        var client = owner.Client;

        var state = await StateAsync(client);
        Assert.Equal(0, state.GetProperty("completedSteps").GetArrayLength());
        Assert.Equal(owner.OrganizationName, state.GetProperty("profile").GetProperty("nameEn").GetString());
        var main = Assert.Single(state.GetProperty("branches").EnumerateArray());
        Assert.Equal("MAIN", main.GetProperty("code").GetString());
        var store = Assert.Single(main.GetProperty("warehouses").EnumerateArray());
        Assert.Equal(1, state.GetProperty("limits").GetProperty("Users").GetProperty("used").GetInt32());
        Assert.Equal(5, state.GetProperty("limits").GetProperty("Users").GetProperty("max").GetInt32());
        Assert.All(state.GetProperty("modules").EnumerateArray(), m => Assert.True(m.GetProperty("enabled").GetBoolean())); // the trial has them all

        // Step 1 cannot be skipped; it renames the organization everywhere.
        Assert.Equal("onboarding.profile_required", await CodeAsync(await client.PutAsJsonAsync("/api/v1/onboarding/1?skip=true", new { })));
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/onboarding/1",
            new { nameEn = "Cafe One", nameAr = "مقهى واحد", legalName = "Cafe One LLC", taxNumber = "300000000000003" })).StatusCode);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");
        Assert.Equal("Cafe One", me.GetProperty("organization").GetProperty("name").GetString());

        // Step 2: region.
        Assert.Equal("onboarding.currency", await CodeAsync(await client.PutAsJsonAsync("/api/v1/onboarding/2",
            new { baseCurrency = "XXX", language = "ar", timeZone = "Asia/Riyadh", fiscalYearStartMonth = 4 })));
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/onboarding/2",
            new { baseCurrency = "SAR", language = "ar", timeZone = "Asia/Riyadh", fiscalYearStartMonth = 4 })).StatusCode);

        // Step 3: rename the main branch and store; a second branch is over the trial's limit of one.
        var mainId = main.GetProperty("id").GetGuid();
        var tooMany = await client.PutAsJsonAsync("/api/v1/onboarding/3",
            new { branches = new object[] { new { id = mainId, nameEn = "Olaya" }, new { code = "B2", nameEn = "Malqa" } } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooMany.StatusCode);
        Assert.Equal("plan.branch_limit", await CodeAsync(tooMany));
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/onboarding/3", new
        {
            branches = new[] { new { id = mainId, nameEn = "Olaya", nameAr = "العليا" } },
            warehouses = new[] { new { id = store.GetProperty("id").GetGuid(), nameEn = "Olaya store" } },
        })).StatusCode);

        // Step 4: switching Inventory off removes its permissions at once, even for the owner.
        Assert.Equal("module.core", await CodeAsync(await client.PutAsJsonAsync("/api/v1/onboarding/4", new { modules = new { Organization = false } })));
        Assert.Equal("module.unknown", await CodeAsync(await client.PutAsJsonAsync("/api/v1/onboarding/4", new { modules = new { Payroll = true } })));
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/onboarding/4", new { modules = new { Inventory = false } })).StatusCode);
        var mine = await client.GetFromJsonAsync<JsonElement>("/api/v1/me/permissions");
        Assert.DoesNotContain("Inventory.Stock.View", mine.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));
        Assert.Contains("Procurement.Request.View", mine.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));

        // Step 5: invitations go through /members; the step itself just completes.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/onboarding/5", new { })).StatusCode);

        state = await StateAsync(client);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, state.GetProperty("completedSteps").EnumerateArray().Select(e => e.GetInt32()));
        var region = state.GetProperty("region");
        Assert.Equal("SAR", region.GetProperty("baseCurrency").GetString());
        Assert.Equal("ar", region.GetProperty("language").GetString());
        Assert.Equal(4, region.GetProperty("fiscalYearStartMonth").GetInt32());
        Assert.False(region.GetProperty("currencyLocked").GetBoolean());
        var renamed = Assert.Single(state.GetProperty("branches").EnumerateArray());
        Assert.Equal("Olaya", renamed.GetProperty("nameEn").GetString());
        Assert.Equal("العليا", renamed.GetProperty("nameAr").GetString());
        Assert.Equal("Olaya store", Assert.Single(renamed.GetProperty("warehouses").EnumerateArray()).GetProperty("nameEn").GetString());
        Assert.False(state.GetProperty("modules").EnumerateArray().Single(m => m.GetProperty("code").GetString() == "Inventory").GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task Only_members_who_manage_settings_can_use_the_wizard()
    {
        var owner = await _s.RegisterOwnerAsync();
        var (requester, _) = await _s.JoinedMemberAsync(owner.Client, await _s.RoleIdAsync(owner.Client, "REQUESTER"));
        var refused = await requester.GetAsync("/api/v1/onboarding");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("auth.forbidden", await CodeAsync(refused));
    }

    private static Task<JsonElement> StateAsync(HttpClient client) => client.GetFromJsonAsync<JsonElement>("/api/v1/onboarding");
}
