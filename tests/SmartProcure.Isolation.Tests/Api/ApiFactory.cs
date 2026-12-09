using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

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
    }

    public HttpClient Client(bool cookies = true) =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = cookies });
}
