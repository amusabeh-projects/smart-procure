using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Persistence.Interceptors;
using SmartProcure.Persistence.Inventory;
using SmartProcure.Persistence.Tenancy;

namespace SmartProcure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();

        services.AddScoped<AuditStampInterceptor>();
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

            // Order matters: soft-delete conversion and audit stamps first, then the tenant guard.
            options.AddInterceptors(
                sp.GetRequiredService<AuditStampInterceptor>(),
                sp.GetRequiredService<TenantWriteGuardInterceptor>(),
                sp.GetRequiredService<TenantSessionContextInterceptor>());
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IInventoryPostingService, InventoryPostingService>();

        services.AddDbContext<PlatformDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Platform") ?? throw new InvalidOperationException("ConnectionStrings:Platform is missing."),
                sql =>
                {
                    sql.MigrationsHistoryTable(PlatformDbContext.MigrationsHistoryTable, "dbo");
                    sql.EnableRetryOnFailure(maxRetryCount: 3);
                }));

        services.AddScoped<ITenantDirectory, TenantDirectory>();
        return services;
    }
}
