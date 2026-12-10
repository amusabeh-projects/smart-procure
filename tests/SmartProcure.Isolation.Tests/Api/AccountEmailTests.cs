using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Organizations;

namespace SmartProcure.Isolation.Tests.Api;

// Phase 3 step 3: email confirmation, password reset and change, sent through the outbox.

[Collection(SqlServerCollection.Name)]
public sealed partial class AccountEmailTests(SqlServerFixture db) : IAsyncLifetime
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
    public async Task A_confirmation_link_confirms_the_email_once()
    {
        var email = await CreateAccountAsync(confirmed: false);
        var client = _api.Client();
        Assert.Equal(HttpStatusCode.Forbidden, (await SignInAsync(client, email, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync("/api/v1/auth/resend-confirmation", new { email })).StatusCode);
        Assert.Empty(_api.Emails.To(email)); // nothing is sent until the outbox runs: it commits with the request
        await _api.DrainOutboxAsync();

        var mail = Assert.Single(_api.Emails.To(email));
        Assert.Equal("Confirm your email for SmartProcure", mail.Subject);
        var token = Token(mail, "confirm-email");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new { token })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new { token })).StatusCode); // once
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(client, email, Password)).StatusCode);
    }

    [Fact]
    public async Task A_new_link_voids_the_older_one()
    {
        var email = await CreateAccountAsync(confirmed: false);
        var client = _api.Client();
        await client.PostAsJsonAsync("/api/v1/auth/resend-confirmation", new { email });
        await _api.DrainOutboxAsync();
        await client.PostAsJsonAsync("/api/v1/auth/resend-confirmation", new { email });
        await _api.DrainOutboxAsync();

        var mails = _api.Emails.To(email);
        Assert.Equal(2, mails.Count);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new { token = Token(mails[0], "confirm-email") })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new { token = Token(mails[1], "confirm-email") })).StatusCode);
    }

    [Fact]
    public async Task Unknown_emails_get_the_same_answer_and_no_email()
    {
        var nobody = $"nobody-{Guid.NewGuid():N}@example.com";
        var client = _api.Client();
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = nobody })).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync("/api/v1/auth/resend-confirmation", new { email = nobody })).StatusCode);
        await _api.DrainOutboxAsync();
        Assert.Empty(_api.Emails.To(nobody));
    }

    [Fact]
    public async Task A_password_reset_changes_the_password_and_signs_out_every_device()
    {
        var email = await CreateAccountAsync(confirmed: true);
        var laptop = _api.Client();
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(laptop, email, Password)).StatusCode);

        var client = _api.Client();
        await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email });
        await _api.DrainOutboxAsync();
        var mail = Assert.Single(_api.Emails.To(email));
        Assert.Equal("Reset your SmartProcure password", mail.Subject);
        var token = Token(mail, "reset-password");

        var weak = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, newPassword = "1234567890" });
        Assert.Equal("auth.weak_password", (await weak.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        const string newPassword = "a much longer new pass phrase";
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, newPassword })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, newPassword = "yet another pass phrase" })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(laptop)).StatusCode); // the old session is gone
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(client, email, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(client, email, newPassword)).StatusCode);
    }

    [Fact]
    public async Task Arabic_speakers_get_the_email_in_arabic_right_to_left()
    {
        var email = await CreateAccountAsync(confirmed: false, language: "ar");
        await _api.Client().PostAsJsonAsync("/api/v1/auth/resend-confirmation", new { email });
        await _api.DrainOutboxAsync();

        var mail = Assert.Single(_api.Emails.To(email));
        Assert.Equal("أكّد بريدك الإلكتروني في SmartProcure", mail.Subject);
        Assert.Contains("dir=\"rtl\"", mail.HtmlBody);
        Assert.StartsWith("https://app.test/confirm-email?token=", LinkRegex().Match(mail.TextBody).Value);
    }

    [Fact]
    public async Task Changing_the_password_keeps_this_device_and_signs_out_the_others()
    {
        var email = await CreateAccountAsync(confirmed: true);
        var laptop = _api.Client();
        var phone = _api.Client();
        var token = (await (await SignInAsync(laptop, email, Password)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        await SignInAsync(phone, email, Password);
        laptop.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var wrong = await laptop.PostAsJsonAsync("/api/v1/auth/change-password", new { currentPassword = "nope", newPassword = "a much longer new pass phrase" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var ok = await laptop.PostAsJsonAsync("/api/v1/auth/change-password", new { currentPassword = Password, newPassword = "a much longer new pass phrase" });
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(laptop)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(phone)).StatusCode);
    }

    private async Task<string> CreateAccountAsync(bool confirmed, string language = "en")
    {
        var email = $"mail-{Guid.NewGuid():N}@example.com";
        var account = new UserAccount(email, _api.Services.GetRequiredService<IPasswordHasher>().Hash(Password), language);
        if (confirmed) account.ConfirmEmail();
        await using (var platform = db.NewPlatformContext())
        {
            platform.UserAccounts.Add(account);
            await platform.SaveChangesAsync();
        }
        await using var app = db.NewAppContext(db.AlphaId);
        var member = new OrganizationUser(account.Id, "Mail test");
        member.Activate();
        app.OrganizationUsers.Add(member);
        await app.SaveChangesAsync();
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

    private static string Token(EmailMessage mail, string path)
    {
        var link = LinkRegex().Match(mail.TextBody).Value;
        Assert.StartsWith($"https://app.test/{path}?token=", link);
        return Uri.UnescapeDataString(link[(link.IndexOf("token=", StringComparison.Ordinal) + 6)..]);
    }

    [GeneratedRegex(@"https://app\.test/\S+")]
    private static partial Regex LinkRegex();
}
