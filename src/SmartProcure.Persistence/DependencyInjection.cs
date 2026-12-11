using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Persistence.Identity;
using SmartProcure.Persistence.Interceptors;
using SmartProcure.Persistence.Inventory;
using SmartProcure.Persistence.Outbox;
using SmartProcure.Persistence.Numbering;
using SmartProcure.Persistence.Platform;
using SmartProcure.Persistence.Provisioning;
using SmartProcure.Persistence.Tenancy;

namespace SmartProcure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();

        services.AddScoped<AuditStampInterceptor>();
        services.AddScoped<DomainEventsInterceptor>();
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<TenantWriteGuardInterceptor>();
        services.AddScoped<TenantSessionContextInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var tenant = sp.GetRequiredService<ITenantContext>();
            var connectionString = sp.GetRequiredService<ITenantConnectionResolver>().GetConnectionString(tenant.TenantId);

            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsHistoryTable(AppDbContext.MigrationsHistoryTable, "dbo");
                sql.EnableRetryOnFailure(maxRetryCount: 3);
            });

            // Order matters: soft-delete conversion and stamps, then domain events and audit rows
            // (which add rows of their own), then the tenant guard, which stamps TenantId on all of them.
            options.AddInterceptors(
                sp.GetRequiredService<AuditStampInterceptor>(),
                sp.GetRequiredService<DomainEventsInterceptor>(),
                sp.GetRequiredService<AuditInterceptor>(),
                sp.GetRequiredService<TenantWriteGuardInterceptor>(),
                sp.GetRequiredService<TenantSessionContextInterceptor>());
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IInventoryPostingService, InventoryPostingService>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();

        services.AddDbContext<PlatformDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Platform") ?? throw new InvalidOperationException("ConnectionStrings:Platform is missing."),
                sql =>
                {
                    sql.MigrationsHistoryTable(PlatformDbContext.MigrationsHistoryTable, "dbo");
                    sql.EnableRetryOnFailure(maxRetryCount: 3);
                }));

        services.AddScoped<ITenantDirectory, TenantDirectory>();
        services.AddScoped<PlatformCatalogSeeder>();
        services.AddScoped<IDocumentNumberService, DocumentNumberService>();
        services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountRecoveryService, AccountRecoveryService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IMemberAccessStore, Authorization.MemberAccessStore>();
        services.AddScoped<IMeService, MeService>();
        services.AddScoped<IPlanLimits, Members.PlanLimits>();
        services.AddScoped<IMemberService, Members.MemberService>();
        services.AddScoped<IInvitationService, Members.InvitationService>();
        services.AddScoped<IOutboxHandler, Members.MemberInviteEmailHandler>();
        services.AddScoped<IOnboardingService, Onboarding.OnboardingService>();
        services.AddScoped<IOutboxHandler, AccountEmailHandler>();
        return services;
    }
}
