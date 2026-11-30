using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;

namespace SmartProcure.Persistence.DesignTime;

// Used only by `dotnet ef`. Connection string comes from SMARTPROCURE_MIGRATIONS_CONNECTION,
// falling back to the docker-compose SQL Server.

internal static class DesignTimeConnection
{
    public static string Get() =>
        Environment.GetEnvironmentVariable("SMARTPROCURE_MIGRATIONS_CONNECTION")
        ?? "Server=localhost,1433;Database=SmartProcure;User Id=sa;Password=SmartProcure_Dev_2026!;TrustServerCertificate=True";
}

internal sealed class NoTenantContext : ITenantContext
{
    public Guid? TenantId => null;
    public TenantState? State => null;
    public bool IsPlatformScope => true;
}

public sealed class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(DesignTimeConnection.Get(), sql => sql.MigrationsHistoryTable(AppDbContext.MigrationsHistoryTable, "dbo"))
            .Options;
        return new AppDbContext(options, new NoTenantContext());
    }
}

public sealed class PlatformDbContextDesignTimeFactory : IDesignTimeDbContextFactory<PlatformDbContext>
{
    public PlatformDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(DesignTimeConnection.Get(), sql => sql.MigrationsHistoryTable(PlatformDbContext.MigrationsHistoryTable, "dbo"))
            .Options;
        return new PlatformDbContext(options);
    }
}
