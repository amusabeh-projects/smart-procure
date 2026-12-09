using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Organizations;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 1: sign-in, refresh rotation, sign-out, sessions, organization switch, and isolation tests 3 and 4.

[Collection(SqlServerCollection.Name)]
public sealed class AuthTests(SqlServerFixture db) : IAsyncLifetime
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
    public async Task Sign_in_returns_a_token_for_the_only_membership_and_the_api_accepts_it()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId]);
        var client = _api.Client();

        var response = await SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-sp_rt=") && c.Contains("httponly") && c.Contains("secure"));

        var token = await AccessTokenAsync(response);
        Assert.Equal(db.AlphaId.ToString(), Claim(token, "tid"));
        Assert.NotNull(Claim(token, "mid"));
        Assert.NotNull(Claim(token, "sid"));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/branches")).StatusCode);
    }

    [Fact]
    public async Task Unknown_email_and_wrong_password_get_the_same_answer_and_five_failures_lock()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId]);
        var client = _api.Client();

        var unknown = await SignInAsync(client, $"nobody-{Guid.NewGuid():N}@example.com", Password);
        var wrong = await SignInAsync(client, email, "wrong password");
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(await CodeAsync(unknown), await CodeAsync(wrong));

        for (var i = 0; i < 4; i++) await SignInAsync(client, email, "wrong password");
        var locked = await SignInAsync(client, email, Password); // right password, but locked now
        Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
        Assert.Equal("auth.locked", await CodeAsync(locked));
    }

    [Fact]
    public async Task An_unconfirmed_email_cannot_sign_in()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId], confirmed: false);
        var response = await SignInAsync(_api.Client(), email, Password);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("auth.email_unconfirmed", await CodeAsync(response));
    }

    [Fact]
    public async Task Refresh_rotates_and_a_reused_token_ends_the_whole_session()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId]);
        var browser = _api.Client();
        var signIn = await SignInAsync(browser, email, Password);
        var firstCookie = RefreshCookie(signIn);

        var refreshed = await RefreshAsync(browser);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.NotEqual(firstCookie, RefreshCookie(refreshed));
        Assert.Equal(db.AlphaId.ToString(), Claim(await AccessTokenAsync(refreshed), "tid"));

        // Someone replays the first (already replaced) token: theft. Both it and the browser's current token stop working.
        var attacker = _api.Client(cookies: false);
        var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        replay.Headers.Add("X-Requested-With", "test");
        replay.Headers.Add("Cookie", $"__Host-sp_rt={firstCookie}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await attacker.SendAsync(replay)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(browser)).StatusCode);
    }

    [Fact]
    public async Task Refresh_needs_the_app_header_and_sign_out_ends_the_session()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId]);
        var browser = _api.Client();
        await SignInAsync(browser, email, Password);

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/api/v1/auth/refresh", null)).StatusCode); // no X-Requested-With

        var signOut = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/sign-out");
        signOut.Headers.Add("X-Requested-With", "test");
        Assert.Equal(HttpStatusCode.NoContent, (await browser.SendAsync(signOut)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(browser)).StatusCode);
    }

    [Fact] // isolation test 3
    public async Task A_tampered_or_foreign_token_is_rejected()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId]);
        var client = _api.Client();
        var token = await AccessTokenAsync(await SignInAsync(client, email, Password));

        // Same signature, payload changed to point at Beta.
        var parts = token.Split('.');
        var payload = JsonSerializer.Deserialize<Dictionary<string, object>>(Base64UrlEncoder.Decode(parts[1]))!;
        payload["tid"] = db.BetaId.ToString();
        var tampered = $"{parts[0]}.{Base64UrlEncoder.Encode(JsonSerializer.Serialize(payload))}.{parts[2]}";

        var foreign = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "smartprocure-api",
            Audience = "smartprocure-web",
            Claims = new Dictionary<string, object> { ["sub"] = Guid.NewGuid().ToString(), ["tid"] = db.BetaId.ToString() },
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('x', 48))), SecurityAlgorithms.HmacSha256),
        });

        foreach (var bad in new[] { tampered, foreign })
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/branches");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bad);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
        }
    }

    [Fact] // isolation test 4
    public async Task Switching_works_only_into_an_organization_with_a_membership()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId, db.BetaId]);
        var browser = _api.Client();
        var first = await AccessTokenAsync(await SignInAsync(browser, email, Password));
        var firstTenant = Guid.Parse(Claim(first, "tid")!);
        var other = firstTenant == db.AlphaId ? db.BetaId : db.AlphaId;
        browser.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", first);

        var switched = await browser.PostAsJsonAsync("/api/v1/auth/switch-tenant", new { tenantId = other });
        Assert.Equal(HttpStatusCode.OK, switched.StatusCode);
        var second = await AccessTokenAsync(switched);
        Assert.Equal(other.ToString(), Claim(second, "tid"));
        Assert.NotEqual(Claim(first, "sid"), Claim(second, "sid")); // a new session: a token is never valid for two tenants

        var nowhere = await browser.PostAsJsonAsync("/api/v1/auth/switch-tenant", new { tenantId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Forbidden, nowhere.StatusCode);
    }

    [Fact]
    public async Task Sessions_are_listed_and_another_device_can_be_signed_out()
    {
        var email = await CreateAccountAsync(tenants: [db.AlphaId]);
        var laptop = _api.Client();
        var phone = _api.Client();
        var laptopToken = await AccessTokenAsync(await SignInAsync(laptop, email, Password));
        var phoneToken = await AccessTokenAsync(await SignInAsync(phone, email, Password));
        laptop.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", laptopToken);

        var sessions = await laptop.GetFromJsonAsync<List<JsonElement>>("/api/v1/auth/sessions");
        Assert.Equal(2, sessions!.Count);
        Assert.Single(sessions, s => s.GetProperty("isCurrent").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await laptop.DeleteAsync($"/api/v1/auth/sessions/{Claim(phoneToken, "sid")}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(laptop)).StatusCode);
    }

    private async Task<string> CreateAccountAsync(Guid[] tenants, bool confirmed = true)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var hasher = _api.Services.GetRequiredService<IPasswordHasher>();
        var account = new UserAccount(email, hasher.Hash(Password), "en");
        if (confirmed) account.ConfirmEmail();
        await using (var platform = db.NewPlatformContext())
        {
            platform.UserAccounts.Add(account);
            await platform.SaveChangesAsync();
        }
        foreach (var tenantId in tenants)
        {
            await using var app = db.NewAppContext(tenantId);
            var member = new OrganizationUser(account.Id, "Test member");
            member.Activate();
            app.OrganizationUsers.Add(member);
            await app.SaveChangesAsync();
        }
        return email;
    }

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/v1/auth/sign-in", new { email, password });

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("X-Requested-With", "test");
        return client.SendAsync(request);
    }

    private static async Task<string> AccessTokenAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static string RefreshCookie(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-sp_rt=")).Split(';')[0]["__Host-sp_rt=".Length..];

    private static string? Claim(string token, string type) =>
        new JsonWebToken(token).Claims.FirstOrDefault(c => c.Type == type)?.Value;
}
