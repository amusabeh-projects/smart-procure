using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Processes;
using SmartProcure.Infrastructure;
using SmartProcure.Persistence;
using SmartProcure.Persistence.Platform;

namespace SmartProcure.Isolation.Tests;

// Document numbering (spec 5.1) and tenant provisioning from an industry template (spec 7.3), wired exactly as in
// production: AddInfrastructure + AddPersistence, connecting as app_tenant and app_platform.

[Collection(SqlServerCollection.Name)]
public sealed class NumberingAndProvisioningTests(SqlServerFixture db) : IAsyncLifetime
{
    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Platform"] = db.PlatformConnectionString,
            ["ConnectionStrings:Tenant"] = db.TenantConnectionString,
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddInfrastructure();
        services.AddPersistence(configuration);
        services.AddScoped<ICurrentUser, NoUser>();
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PlatformCatalogSeeder>().SeedAsync(); // plans, industries, templates
    }

    public async Task DisposeAsync() => await _services.DisposeAsync();

    [Fact]
    public async Task Concurrent_numbers_are_unique_and_consecutive()
    {
        var key = await CreateSequenceAsync(db.AlphaId, SequenceResetPolicy.Never, "{PREFIX}-{00000}");
        var numbers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => NextAsync(db.AlphaId, key, null, new DateOnly(2026, 12, 9))));
        Assert.Equal(Enumerable.Range(1, 20).Select(i => $"{key}-{i:00000}"), numbers.Order());
    }

    [Fact]
    public async Task Yearly_sequences_restart_in_a_new_year_and_each_tenant_has_its_own()
    {
        var key = await CreateSequenceAsync(db.AlphaId, SequenceResetPolicy.Yearly, "{PREFIX}-{YYYY}-{0000}");
        await CreateSequenceAsync(db.BetaId, SequenceResetPolicy.Yearly, "{PREFIX}/{YY}/{000}", key);

        Assert.Equal($"{key}-2026-0001", await NextAsync(db.AlphaId, key, null, new DateOnly(2026, 12, 31)));
        Assert.Equal($"{key}-2026-0002", await NextAsync(db.AlphaId, key, null, new DateOnly(2026, 12, 31)));
        Assert.Equal($"{key}-2027-0001", await NextAsync(db.AlphaId, key, null, new DateOnly(2027, 1, 1))); // new year row
        Assert.Equal($"{key}-2026-0003", await NextAsync(db.AlphaId, key, null, new DateOnly(2026, 12, 31))); // late 2026 document
        Assert.Equal($"{key}/26/001", await NextAsync(db.BetaId, key, null, new DateOnly(2026, 6, 1))); // Beta unaffected
    }

    [Fact]
    public async Task A_branch_without_its_own_sequence_uses_the_organization_one()
    {
        var key = await CreateSequenceAsync(db.AlphaId, SequenceResetPolicy.Never, "{PREFIX}-{000}");
        Assert.Equal($"{key}-001", await NextAsync(db.AlphaId, key, db.AlphaBranchId, new DateOnly(2026, 1, 1)));

        var ex = await Assert.ThrowsAsync<DomainException>(() => NextAsync(db.AlphaId, "NO-SUCH-KEY", null, new DateOnly(2026, 1, 1)));
        Assert.Equal("numbering.missing", ex.Code);
    }

    [Fact]
    public async Task Provisioning_creates_a_working_restaurant_tenant_in_under_two_seconds()
    {
        await ProvisionAsync("General", $"warm-{Short()}"); // first run pays for EF model building

        var watch = Stopwatch.StartNew();
        var created = await ProvisionAsync("Restaurant", $"resto-{Short()}");
        watch.Stop();
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"Provisioning took {watch.Elapsed.TotalMilliseconds:0} ms.");
        Assert.Equal("Restaurant v1", created.TemplateUsed);

        await using (var scope = TenantScope(created.TenantId))
        {
            var app = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await app.Organizations.CountAsync());
            Assert.Equal(6, await app.Roles.CountAsync());
            Assert.True(await app.UserRoleAssignments.AnyAsync(a => a.OrganizationUserId == created.OwnerMembershipId));
            Assert.Equal(6, await app.DocumentSequences.CountAsync());
            Assert.Equal(8 + 6, await app.UnitsOfMeasure.CountAsync());
            Assert.True(await app.ProductCategories.AnyAsync(c => c.Code == "SEAFOOD" && c.ParentCategoryId != null));
            Assert.True(await app.TenantModules.AllAsync(m => m.IsEnabled)); // the free trial includes every module

            var types = await app.RequestTypes.ToListAsync();
            Assert.Equal(new[] { "KITCHEN-SUPPLY", "MAINTENANCE", "STORE-ISSUE" }, types.Select(t => t.Code).Order());
            Assert.All(types, t => Assert.NotNull(t.CurrentVersionId));
            Assert.Equal(2, await app.WorkflowVersions.CountAsync(w => w.Status == VersionStatus.Published));

            var owner = await app.Roles.Include(r => r.Permissions).SingleAsync(r => r.IsOwner);
            Assert.Contains(owner.Permissions, p => p.PermissionCode == "Procurement.Request.Approve");
            Assert.DoesNotContain(owner.Permissions, p => p.PermissionCode.StartsWith("Platform.", StringComparison.Ordinal));

            var year = DateTime.UtcNow.Year;
            Assert.Equal($"PO-{year}-00001", await scope.ServiceProvider.GetRequiredService<IDocumentNumberService>()
                .NextAsync(DocumentNumberKeys.PurchaseOrder, created.MainBranchId, DateOnly.FromDateTime(DateTime.UtcNow)));
        }

        await using var alpha = db.NewAppContext(db.AlphaId, db.TenantConnectionString);
        Assert.False(await alpha.Roles.AnyAsync(r => r.TenantId == created.TenantId)); // RLS: invisible to other tenants
    }

    [Fact]
    public async Task Provisioning_refuses_a_taken_slug_and_unknown_inputs_without_writing_anything()
    {
        var slug = $"dup-{Short()}";
        await ProvisionAsync("Retail", slug); // Retail has no template of its own yet: uses General

        var taken = await Assert.ThrowsAsync<DomainException>(() => ProvisionAsync("Retail", slug));
        Assert.Equal("tenant.slug-taken", taken.Code);
        var badSlug = await Assert.ThrowsAsync<DomainException>(() => ProvisionAsync("Retail", "Bad Slug!"));
        Assert.Equal("tenant.slug", badSlug.Code);
        var industry = await Assert.ThrowsAsync<DomainException>(() => ProvisionAsync("Mining", $"m-{Short()}"));
        Assert.Equal("tenant.industry", industry.Code);

        await using var platform = db.NewPlatformContext();
        Assert.Equal(1, await platform.Tenants.CountAsync(t => t.Slug == slug));
        Assert.False(await platform.Tenants.AnyAsync(t => t.Slug.StartsWith("m-")));
    }

    private async Task<ProvisionedTenant> ProvisionAsync(string industry, string slug)
    {
        Guid ownerId;
        await using (var platform = db.NewPlatformContext())
        {
            var account = new UserAccount($"{Short()}@example.com", "not-a-real-hash", "ar");
            platform.UserAccounts.Add(account);
            await platform.SaveChangesAsync();
            ownerId = account.Id;
        }
        await using var scope = _services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetPlatformScope();
        return await scope.ServiceProvider.GetRequiredService<ITenantProvisioningService>().ProvisionAsync(
            new ProvisionTenantRequest("مطعم الاختبار", slug, industry, "SA", "SAR", "ar", "Asia/Riyadh", ownerId, "Owner"));
    }

    private async Task<string> CreateSequenceAsync(Guid tenantId, SequenceResetPolicy reset, string pattern, string? key = null)
    {
        key ??= $"T{Short()[..8]}".ToUpperInvariant();
        await using var app = db.NewAppContext(tenantId);
        app.DocumentSequences.Add(new DocumentSequence(key, null, key, pattern, reset, DocumentSequence.PeriodFor(reset, new DateOnly(2026, 1, 1))));
        await app.SaveChangesAsync();
        return key;
    }

    private async Task<string> NextAsync(Guid tenantId, string key, Guid? branchId, DateOnly date)
    {
        await using var scope = TenantScope(tenantId);
        return await scope.ServiceProvider.GetRequiredService<IDocumentNumberService>().NextAsync(key, branchId, date);
    }

    private AsyncServiceScope TenantScope(Guid tenantId)
    {
        var scope = _services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetTenant(tenantId, TenantState.Active);
        return scope;
    }

    private static string Short() => Guid.NewGuid().ToString("N")[..12];

    private sealed class NoUser : ICurrentUser
    {
        public Guid? UserAccountId => null;
        public Guid? MembershipId => null;
        public bool IsAuthenticated => false;
    }
}
