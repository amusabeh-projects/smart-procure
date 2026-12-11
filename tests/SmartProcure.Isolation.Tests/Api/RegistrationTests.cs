using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 4: self-registration (spec section 3), end to end through the real API.

[Collection(SqlServerCollection.Name)]
public sealed partial class RegistrationTests(SqlServerFixture db) : IAsyncLifetime
{
    private const string Password = "a long and unusual pass phrase";
    private ApiFactory _api = null!;

    public Task InitializeAsync()
    {
        _api = new ApiFactory(db);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task Sign_up_confirm_set_up_mfa_and_land_in_the_new_organization()
    {
        var (email, slug) = New();
        var browser = _api.Client();

        var registered = await RegisterAsync(browser, email, slug, country: "SA");
        Assert.Equal(HttpStatusCode.Accepted, registered.StatusCode);
        Assert.Equal("auth.email_unconfirmed", await CodeAsync(await SignInAsync(browser, email)));

        // The confirmation email, in Arabic for a Saudi sign-up.
        await _api.DrainOutboxAsync();
        var mail = Assert.Single(_api.Emails.To(email));
        Assert.Equal("أكّد بريدك الإلكتروني في SmartProcure", mail.Subject);
        var token = Uri.UnescapeDataString(TokenRegex().Match(mail.TextBody).Groups[1].Value);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsJsonAsync("/api/v1/auth/confirm-email", new { token })).StatusCode);

        // The new owner must set up MFA first; finishing the setup signs them in.
        var step = await (await SignInAsync(browser, email)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("mfa_setup_required", step.GetProperty("status").GetString());
        var challenge = step.GetProperty("challenge").GetString();
        var setup = await (await browser.PostAsJsonAsync("/api/v1/auth/mfa/setup", new { challenge })).Content.ReadFromJsonAsync<JsonElement>();
        var secret = Totp.FromBase32(setup.GetProperty("secret").GetString()!);
        var enabled = await browser.PostAsJsonAsync("/api/v1/auth/mfa/enable",
            new { challenge, code = Totp.CodeAt(secret, Totp.StepAt(DateTime.UtcNow)) });
        var accessToken = (await enabled.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("session").GetProperty("accessToken").GetString()!;

        await using var platform = db.NewPlatformContext();
        var tenant = await platform.Tenants.SingleAsync(t => t.Slug == slug);
        Assert.Equal(TenantState.Trial, tenant.State);
        Assert.Equal("SAR", tenant.BaseCurrencyCode);
        Assert.Equal("ar", tenant.DefaultLanguage);
        Assert.Equal("Asia/Riyadh", tenant.TimeZone);
        Assert.Equal(tenant.Id.ToString(), new JsonWebToken(accessToken).Claims.Single(c => c.Type == "tid").Value);

        browser.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var branches = await browser.GetFromJsonAsync<JsonElement>("/api/v1/branches");
        Assert.Contains("MAIN", branches.GetRawText()); // the template's main branch
    }

    [Fact]
    public async Task An_email_that_already_has_an_account_gets_the_same_answer_and_a_notice()
    {
        var (email, slug) = New();
        var client = _api.Client();
        await RegisterAsync(client, email, slug, country: "US"); // English account; the notice follows its language

        var (_, secondSlug) = New();
        var again = await RegisterAsync(client, email, secondSlug);
        Assert.Equal(HttpStatusCode.Accepted, again.StatusCode); // same answer as a new sign-up

        await using (var platform = db.NewPlatformContext())
        {
            Assert.False(await platform.Tenants.AnyAsync(t => t.Slug == secondSlug)); // nothing created
        }
        await _api.DrainOutboxAsync();
        Assert.Contains(_api.Emails.To(email), m => m.Subject == "You already have a SmartProcure account");
    }

    [Fact]
    public async Task The_address_check_explains_why_a_slug_cannot_be_used()
    {
        var client = _api.Client();
        Assert.False(await AvailableAsync(client, "alpha"));     // taken by the fixture
        Assert.False(await AvailableAsync(client, "admin"));     // reserved
        Assert.False(await AvailableAsync(client, "Bad Slug"));  // format
        Assert.False(await AvailableAsync(client, "ab"));        // too short
        Assert.True(await AvailableAsync(client, $"cafe-{Guid.NewGuid():N}"[..20]));
    }

    [Theory]
    [InlineData("1234567890", "SA", "auth.weak_password")]
    [InlineData(Password, "ZZ", "register.country")]
    public async Task Invalid_sign_ups_are_refused_before_anything_is_written(string password, string country, string code)
    {
        var (email, slug) = New();
        var response = await RegisterAsync(_api.Client(), email, slug, country, password);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(code, await CodeAsync(response));

        await using var platform = db.NewPlatformContext();
        Assert.False(await platform.UserAccounts.AnyAsync(a => a.NormalizedEmail == UserAccount.Normalize(email)));
        Assert.False(await platform.Tenants.AnyAsync(t => t.Slug == slug));
    }

    [Fact]
    public async Task Unconfirmed_trials_are_suspended_after_seven_days_and_confirmed_ones_are_not()
    {
        var (lazyEmail, lazySlug) = New();
        var (keenEmail, keenSlug) = New();
        var client = _api.Client();
        await RegisterAsync(client, lazyEmail, lazySlug);
        await RegisterAsync(client, keenEmail, keenSlug);
        await using (var platform = db.NewPlatformContext())
        {
            (await platform.UserAccounts.SingleAsync(a => a.NormalizedEmail == UserAccount.Normalize(keenEmail))).ConfirmEmail();
            await platform.SaveChangesAsync();
        }
        await AgeAsync(lazySlug, days: 8);
        await AgeAsync(keenSlug, days: 8);

        await using (var scope = _api.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetPlatformScope();
            Assert.True(await scope.ServiceProvider.GetRequiredService<IRegistrationService>().SuspendUnconfirmedAsync() >= 1);
        }

        await using var check = db.NewPlatformContext();
        Assert.Equal(TenantState.Suspended, (await check.Tenants.SingleAsync(t => t.Slug == lazySlug)).State);
        Assert.Equal(TenantState.Trial, (await check.Tenants.SingleAsync(t => t.Slug == keenSlug)).State);
    }

    private async Task AgeAsync(string slug, int days)
    {
        await using var connection = new SqlConnection(db.AdminConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("UPDATE platform.Tenants SET CreatedAt = DATEADD(day, -@days, CreatedAt) WHERE Slug = @slug;", connection);
        command.Parameters.AddWithValue("@days", days);
        command.Parameters.AddWithValue("@slug", slug);
        await command.ExecuteNonQueryAsync();
    }

    private static (string Email, string Slug) New()
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        return ($"owner-{id}@example.com", $"resto-{id}");
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string slug, string country = "AE", string password = Password) =>
        client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Test Owner",
            email,
            password,
            organizationName = "مطعم التجربة",
            slug,
            industryCode = "Restaurant",
            countryCode = country,
        });

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/v1/auth/sign-in", new { email, password = Password });

    private static async Task<bool> AvailableAsync(HttpClient client, string slug) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/v1/auth/slug-available?slug={Uri.EscapeDataString(slug)}")).GetProperty("available").GetBoolean();

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [GeneratedRegex(@"https://app\.test/confirm-email\?token=(\S+)")]
    private static partial Regex TokenRegex();
}
