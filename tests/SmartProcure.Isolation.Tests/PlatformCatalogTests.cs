using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Platform;
using SmartProcure.Persistence.Platform;

namespace SmartProcure.Isolation.Tests;

// Platform, identity and ref tables (Phase 2 spec 4.1) and the catalog seeder (spec 7.3).
// These are platform data: no TenantId, no RLS; app_platform reads and writes them, ref is read-only.

[Collection(SqlServerCollection.Name)]
public sealed class PlatformCatalogTests(SqlServerFixture db)
{
    [Fact]
    public async Task Reference_data_is_seeded_by_the_model()
    {
        await using var platform = db.NewPlatformContext(db.PlatformConnectionString);
        Assert.Equal(2, (await platform.Currencies.SingleAsync(c => c.Code == "SAR")).MinorUnits);
        Assert.Equal(3, (await platform.Currencies.SingleAsync(c => c.Code == "KWD")).MinorUnits);
        Assert.Equal("SAR", (await platform.Countries.SingleAsync(c => c.Code == "SA")).DefaultCurrencyCode);
        Assert.True((await platform.Languages.SingleAsync(l => l.Code == "ar")).IsRtl);
        Assert.Equal(8, await platform.SystemUnits.CountAsync());
    }

    [Fact]
    public async Task Catalog_seeder_adds_everything_once_and_is_idempotent()
    {
        await using (var platform = db.NewPlatformContext(db.PlatformConnectionString))
        {
            await new PlatformCatalogSeeder(platform).SeedAsync();
        }
        await using (var platform = db.NewPlatformContext(db.PlatformConnectionString))
        {
            var second = await new PlatformCatalogSeeder(platform).SeedAsync();
            Assert.Equal(0, second.Total);

            Assert.Equal(PlatformCatalog.AllModules.Count, await platform.ModuleDefinitions.CountAsync());
            Assert.Equal(PlatformCatalog.AllPermissions.Count, await platform.PermissionDefinitions.CountAsync());
            Assert.Equal(PlatformCatalog.AllIndustries.Count, await platform.Industries.CountAsync());
            Assert.Equal(PlatformCatalog.AllPlans.Count, await platform.SubscriptionPlans.CountAsync());
            Assert.True(await platform.PermissionDefinitions.AnyAsync(p => p.Code == "Procurement.Request.Approve" && !p.IsPlatform));
            Assert.True(await platform.PermissionDefinitions.AnyAsync(p => p.Code == "Platform.Tenant.Manage" && p.IsPlatform));

            var basic = await platform.SubscriptionPlans.SingleAsync(p => p.Code == "Basic");
            var modules = await platform.PlanFeatures.Where(f => f.PlanId == basic.Id).Select(f => f.ModuleCode).ToListAsync();
            Assert.DoesNotContain(PlatformCatalog.Modules.Inventory, modules);
        }
    }

    [Fact]
    public async Task A_permission_for_an_unknown_module_is_rejected()
    {
        await using var platform = db.NewPlatformContext(db.PlatformConnectionString);
        platform.PermissionDefinitions.Add(new PermissionDefinition("Payroll.Salary.View", false));
        await Assert.ThrowsAsync<DbUpdateException>(() => platform.SaveChangesAsync()); // FK to ModuleDefinitions.Code
    }

    [Fact]
    public async Task Reference_data_is_read_only_for_app_platform()
    {
        await using var connection = new SqlConnection(db.PlatformConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("UPDATE ref.Currencies SET MinorUnits = 0 WHERE Code = 'SAR';", connection);
        var ex = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(229, ex.Number);
    }

    [Fact]
    public async Task A_tenant_needs_a_known_currency_and_language()
    {
        await using var platform = db.NewPlatformContext();
        platform.Tenants.Add(new Tenant("Gamma", $"gamma-{Guid.NewGuid():N}"[..20], "XXX", "en", "Asia/Riyadh", null));
        await Assert.ThrowsAsync<DbUpdateException>(() => platform.SaveChangesAsync());
    }

    [Fact]
    public async Task Refresh_tokens_rotate_within_their_family_and_hashes_are_unique()
    {
        var now = DateTime.UtcNow;
        Guid userId, firstId, secondId;
        await using (var platform = db.NewPlatformContext(db.PlatformConnectionString))
        {
            var user = new UserAccount($"rt-{Guid.NewGuid():N}@example.com", "hash", "en");
            platform.UserAccounts.Add(user);
            var first = new RefreshToken(user.Id, db.AlphaId, Guid.NewGuid(), TokenHash.Of(TokenHash.NewToken()), now, now.AddDays(14));
            platform.RefreshTokens.Add(first);
            await platform.SaveChangesAsync();

            var second = first.Rotate(TokenHash.Of(TokenHash.NewToken()), now.AddMinutes(1), now.AddDays(14));
            platform.RefreshTokens.Add(second);
            await platform.SaveChangesAsync();
            (userId, firstId, secondId) = (user.Id, first.Id, second.Id);
        }

        await using (var platform = db.NewPlatformContext(db.PlatformConnectionString))
        {
            var tokens = await platform.RefreshTokens.Where(t => t.UserAccountId == userId).ToListAsync();
            Assert.Single(tokens.Select(t => t.FamilyId).Distinct());
            Assert.Equal(secondId, tokens.Single(t => t.Id == firstId).ReplacedById);
            Assert.True(tokens.Single(t => t.Id == secondId).IsActive(now.AddMinutes(2)));

            var duplicate = tokens.Single(t => t.Id == secondId);
            platform.RefreshTokens.Add(new RefreshToken(userId, null, Guid.NewGuid(), duplicate.TokenHash, now, now.AddDays(1)));
            await Assert.ThrowsAsync<DbUpdateException>(() => platform.SaveChangesAsync());
        }
    }
}
