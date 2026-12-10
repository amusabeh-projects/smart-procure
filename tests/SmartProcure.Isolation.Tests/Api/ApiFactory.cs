using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Isolation.Tests.Api;

/// <summary>The real API (Program.cs) against the test SQL Server, connecting as app_tenant and app_platform.</summary>
public sealed class ApiFactory(SqlServerFixture db) : WebApplicationFactory<Program>
{
    public const string SigningKey = "test-signing-key-0123456789-abcdefghijklmnop";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Tenant", db.TenantConnectionString);
        builder.UseSetting("ConnectionStrings:Platform", db.PlatformConnectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Outbox:Enabled", "false");
        builder.UseSetting("Auth:SignInPerMinute", "1000"); // the tests sign in many times from one address
        builder.UseSetting("Auth:RefreshReuseGraceSeconds", "0"); // a reused token is theft at once
        builder.UseSetting("Auth:EmailPerHour", "1000");
        builder.UseSetting("Auth:RegisterPerHour", "1000");
        builder.UseSetting("App:PublicUrl", "https://app.test");
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }

    /// <summary>Every email the API sent, instead of SMTP.</summary>
    public CapturedEmails Emails { get; } = new();

    /// <summary>Runs the outbox until nothing is due, as the background worker would.</summary>
    public async Task DrainOutboxAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetPlatformScope();
        var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
        while (await processor.ProcessBatchAsync(100, CancellationToken.None) > 0)
        {
        }
    }

    public HttpClient Client(bool cookies = true) =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = cookies });
}

public sealed class CapturedEmails : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyList<EmailMessage> To(string address) => _sent.Where(m => m.To.Equals(address, StringComparison.OrdinalIgnoreCase)).ToList();

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
