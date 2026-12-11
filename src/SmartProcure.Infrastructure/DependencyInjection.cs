using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Infrastructure.Email;
using SmartProcure.Infrastructure.Identity;
using SmartProcure.Infrastructure.Outbox;
using SmartProcure.Infrastructure.Registration;
using SmartProcure.Infrastructure.Tenancy;

namespace SmartProcure.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

/// <summary>
/// Shared database for every tenant today. When dedicated databases arrive, look up the tenant's
/// ConnectionKey (via ITenantDirectory) and read that secret from Key Vault here.
/// </summary>
public sealed class ConfigurationConnectionResolver(IConfiguration configuration) : ITenantConnectionResolver
{
    public string GetConnectionString(Guid? tenantId) =>
        configuration.GetConnectionString("Tenant")
        ?? throw new InvalidOperationException("ConnectionStrings:Tenant is missing.");
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantContextSetter>(sp => sp.GetRequiredService<TenantContext>());
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddDataProtection().SetApplicationName("SmartProcure");
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddSingleton<IAccountEmailTemplates, AccountEmailTemplates>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<IConfiguration>()["Email:Provider"] == "Acs"
            ? new AcsEmailSender(sp.GetRequiredService<IConfiguration>())
            : new SmtpEmailSender(sp.GetRequiredService<IConfiguration>()));
        services.AddSingleton<ITenantConnectionResolver, ConfigurationConnectionResolver>();
        services.AddHttpClient<ICaptchaVerifier, TurnstileCaptchaVerifier>(c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<UnconfirmedSignupWorker>();
        return services;
    }
}
