using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Identity;

namespace SmartProcure.Isolation.Tests.Api;

/// <summary>
/// End-to-end setups through the real API: a registered organization whose owner has finished MFA setup, invitations
/// read from the captured emails, and plain accounts. Shared by the members and onboarding tests.
/// </summary>
public sealed partial class Scenario(ApiFactory api, SqlServerFixture db)
{
    public const string Password = "a long and unusual pass phrase";

    public sealed record Owner(HttpClient Client, string Email, Guid TenantId, string Slug, string OrganizationName);

    public sealed record Invitation(Guid MemberId, string Email, string Token);

    /// <summary>Sign-up, confirmation, MFA setup: a FreeTrial organization (Restaurant template) and its signed-in owner.</summary>
    public async Task<Owner> RegisterOwnerAsync()
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        var email = $"owner-{id}@example.com";
        var slug = $"org-{id}";
        var name = $"Test Org {id}";
        var client = api.Client();

        var registered = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Owner", email, password = Password, organizationName = name, slug, industryCode = "Restaurant", countryCode = "US",
        });
        Assert.Equal(HttpStatusCode.Accepted, registered.StatusCode);

        await api.DrainOutboxAsync();
        var confirm = Link(Assert.Single(api.Emails.To(email)), "confirm-email");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new { token = confirm })).StatusCode);

        var step = await (await SignInAsync(client, email)).Content.ReadFromJsonAsync<JsonElement>();
        var challenge = step.GetProperty("challenge").GetString();
        var setup = await (await client.PostAsJsonAsync("/api/v1/auth/mfa/setup", new { challenge })).Content.ReadFromJsonAsync<JsonElement>();
        var secret = Totp.FromBase32(setup.GetProperty("secret").GetString()!);
        var enabled = await client.PostAsJsonAsync("/api/v1/auth/mfa/enable", new { challenge, code = Code(secret) });
        var token = (await enabled.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("session").GetProperty("accessToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await using var platform = db.NewPlatformContext();
        var tenantId = await platform.Tenants.Where(t => t.Slug == slug).Select(t => t.Id).SingleAsync();
        return new Owner(client, email, tenantId, slug, name);
    }

    public async Task<Guid> RoleIdAsync(HttpClient client, string code)
    {
        var roles = await client.GetFromJsonAsync<List<JsonElement>>("/api/v1/roles");
        return roles!.Single(r => r.GetProperty("code").GetString() == code).GetProperty("id").GetGuid();
    }

    public Task<HttpResponseMessage> PostInviteAsync(HttpClient inviter, string email, Guid roleId) =>
        inviter.PostAsJsonAsync("/api/v1/members/invitations", new
        {
            email,
            displayName = "New member",
            roles = new[] { new { roleId, scopeType = "Organization", scopeId = (Guid?)null } },
        });

    /// <summary>Invites the email with one organization-wide role and returns the link's token from the email.</summary>
    public async Task<Invitation> InviteAsync(HttpClient inviter, Guid roleId, string? email = null)
    {
        email ??= $"invitee-{Guid.NewGuid():N}@example.com";
        var response = await PostInviteAsync(inviter, email, roleId);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var memberId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        return new Invitation(memberId, email, await LatestInviteTokenAsync(email));
    }

    public async Task<string> LatestInviteTokenAsync(string email)
    {
        await api.DrainOutboxAsync();
        return Link(api.Emails.To(email).Last(m => m.TextBody.Contains("/accept-invite?")), "accept-invite");
    }

    public static Task<HttpResponseMessage> AcceptAsync(HttpClient client, string token, string? password = Password, string? displayName = null) =>
        client.PostAsJsonAsync("/api/v1/auth/invitations/accept", new { token, password, displayName });

    public static Task<HttpResponseMessage> PreviewAsync(HttpClient client, string token) =>
        client.PostAsJsonAsync("/api/v1/auth/invitations/preview", new { token });

    /// <summary>An invited person who accepted and is signed in (no MFA).</summary>
    public async Task<(HttpClient Client, Invitation Invitation)> JoinedMemberAsync(HttpClient inviter, Guid roleId)
    {
        var invitation = await InviteAsync(inviter, roleId);
        var client = api.Client();
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(client, invitation.Token)).StatusCode);
        await SignInAsAsync(client, invitation.Email);
        return (client, invitation);
    }

    /// <summary>A confirmed account with a password and no organization.</summary>
    public async Task<string> AccountAsync()
    {
        var email = $"person-{Guid.NewGuid():N}@example.com";
        var account = new UserAccount(email, api.Services.GetRequiredService<IPasswordHasher>().Hash(Password), "en");
        account.ConfirmEmail();
        await using var platform = db.NewPlatformContext();
        platform.UserAccounts.Add(account);
        await platform.SaveChangesAsync();
        return email;
    }

    public static async Task SignInAsAsync(HttpClient client, string email)
    {
        var response = await SignInAsync(client, email);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await AccessTokenAsync(response));
    }

    public static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/v1/auth/sign-in", new { email, password = Password });

    public static async Task<HttpResponseMessage> RefreshAsync(HttpClient client)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("X-Requested-With", "test");
        var response = await client.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        }
        return response;
    }

    public static async Task<string> AccessTokenAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

    public static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    public static string Code(byte[] secret) => Totp.CodeAt(secret, Totp.StepAt(DateTime.UtcNow));

    private static string Link(EmailMessage mail, string path)
    {
        var match = LinkRegex().Match(mail.TextBody);
        Assert.True(match.Success && match.Groups[1].Value == path, $"No {path} link in: {mail.TextBody}");
        return Uri.UnescapeDataString(match.Groups[2].Value);
    }

    [GeneratedRegex(@"https://app\.test/([a-z-]+)\?token=(\S+)")]
    private static partial Regex LinkRegex();
}
