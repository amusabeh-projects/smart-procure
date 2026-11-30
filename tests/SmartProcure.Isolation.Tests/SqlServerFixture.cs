using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;
using SmartProcure.Infrastructure.Tenancy;
using SmartProcure.Persistence;
using SmartProcure.Persistence.Interceptors;
using SmartProcure.Persistence.Security;
using Testcontainers.MsSql;

namespace SmartProcure.Isolation.Tests;

/// <summary>
/// One real SQL Server 2022 per test run, with the full schema, RLS, the app_tenant/app_platform
/// principals and two seeded tenants: Alpha and Beta.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string TenantPassword = "Tenant_Test_2026!";
    public const string PlatformPassword = "Platform_Test_2026!";

    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string AdminConnectionString { get; private set; } = "";
    public string TenantConnectionString { get; private set; } = "";

    public Guid AlphaId { get; } = SequentialGuid.NewGuid();
    public Guid BetaId { get; } = SequentialGuid.NewGuid();
    public Guid AlphaBranchId { get; private set; }
    public Guid BetaBranchId { get; private set; }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var admin = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "SmartProcureTests",
            TrustServerCertificate = true,
        };
        AdminConnectionString = admin.ConnectionString;
        TenantConnectionString = new SqlConnectionStringBuilder(AdminConnectionString)
        {
            UserID = "app_tenant",
            Password = TenantPassword,
        }.ConnectionString;

        // Platform tables first (creates the database), then tenant tables, then RLS + FKs.
        await using (var platform = NewPlatformContext())
        {
            await platform.Database.EnsureCreatedAsync();
        }
        await using (var app = NewAppContext(null, AdminConnectionString))
        {
            await app.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
        }
        await ExecuteBatchesAsync(AdminConnectionString,
            TenantSecurityScriptGenerator.SplitBatches(TenantSecurityScriptGenerator.LoadEmbeddedScript()));
        await CreatePrincipalsAsync();
        await SeedAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public PlatformDbContext NewPlatformContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>().UseSqlServer(AdminConnectionString).Options);

    /// <summary>An AppDbContext wired exactly like production: audit, write guard, session context.</summary>
    public AppDbContext NewAppContext(Guid? tenantId, string? connectionString = null)
    {
        var tenant = new TenantContext();
        if (tenantId is { } id) tenant.SetTenant(id, TenantState.Active);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString ?? AdminConnectionString)
            .AddInterceptors(
                new AuditStampInterceptor(new TestUser(), new TestClock()),
                new TenantWriteGuardInterceptor(tenant),
                new TenantSessionContextInterceptor(tenant))
            .Options;
        return new AppDbContext(options, tenant);
    }

    private async Task SeedAsync()
    {
        await using (var platform = NewPlatformContext())
        {
            platform.Tenants.Add(WithId(new Tenant("Alpha Coffee", "alpha", "SAR", "en", "Asia/Riyadh", null), AlphaId));
            platform.Tenants.Add(WithId(new Tenant("Beta Builders", "beta", "SAR", "ar", "Asia/Riyadh", null), BetaId));
            await platform.SaveChangesAsync();
        }

        AlphaBranchId = await SeedTenantAsync(AlphaId, "ALPHA");
        BetaBranchId = await SeedTenantAsync(BetaId, "BETA");
    }

    private async Task<Guid> SeedTenantAsync(Guid tenantId, string prefix)
    {
        await using var db = NewAppContext(tenantId);
        var main = new Branch($"{prefix}-MAIN", TranslatedText.Of("en", $"{prefix} main"));
        var second = new Branch($"{prefix}-2", TranslatedText.Of("en", $"{prefix} second"));
        db.Branches.AddRange(main, second);
        db.Warehouses.Add(new Warehouse($"{prefix}-WH1", TranslatedText.Of("en", $"{prefix} store"), main.Id));
        await db.SaveChangesAsync();
        return main.Id;
    }

    private async Task CreatePrincipalsAsync()
    {
        var master = new SqlConnectionStringBuilder(AdminConnectionString) { InitialCatalog = "master" }.ConnectionString;
        await ExecuteBatchesAsync(master,
        [
            $"CREATE LOGIN app_tenant WITH PASSWORD = '{TenantPassword}', CHECK_POLICY = OFF;",
            $"CREATE LOGIN app_platform WITH PASSWORD = '{PlatformPassword}', CHECK_POLICY = OFF;",
        ]);
        await ExecuteBatchesAsync(AdminConnectionString,
        [
            "CREATE USER app_tenant FOR LOGIN app_tenant;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::org TO app_tenant;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::catalog TO app_tenant;",
            "CREATE USER app_platform FOR LOGIN app_platform;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::platform TO app_platform;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[identity] TO app_platform;",
            "GRANT SELECT ON SCHEMA::org TO app_platform;",
            "GRANT SELECT ON SCHEMA::catalog TO app_platform;",
        ]);
    }

    public static async Task ExecuteBatchesAsync(string connectionString, IEnumerable<string> batches)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var batch in batches)
        {
            await using var command = new SqlCommand(batch, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static T WithId<T>(T entity, Guid id) where T : Entity
    {
        typeof(Entity).GetProperty(nameof(Entity.Id))!.SetValue(entity, id);
        return entity;
    }

    private sealed class TestUser : ICurrentUser
    {
        public Guid? UserAccountId => null;
        public Guid? MembershipId => null;
        public bool IsAuthenticated => false;
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "sqlserver";
}
