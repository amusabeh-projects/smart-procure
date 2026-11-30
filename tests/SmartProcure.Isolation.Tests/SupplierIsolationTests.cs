using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Suppliers;

namespace SmartProcure.Isolation.Tests;

// Supplier schema (Phase 2 spec 4.4). Same attack patterns as TenantIsolationTests, plus the
// append-only rule for SupplierPriceHistory.

[Collection(SqlServerCollection.Name)]
public sealed class SupplierIsolationTests(SqlServerFixture db)
{
    [Fact] // 6
    public async Task Alpha_cannot_load_a_Beta_supplier_or_its_prices()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        Assert.Null(await alpha.Suppliers.FirstOrDefaultAsync(s => s.Id == db.Beta.SupplierId));
        Assert.Null(await alpha.SupplierProducts.FirstOrDefaultAsync(p => p.Id == db.Beta.SupplierProductId));
        Assert.False(await alpha.SupplierPriceHistory.AnyAsync(h => h.SupplierProductId == db.Beta.SupplierProductId));
        Assert.False(await alpha.SupplierContacts.AnyAsync(c => c.SupplierId == db.Beta.SupplierId));
    }

    [Fact] // 7
    public async Task Saving_a_Beta_supplier_in_Alpha_scope_throws()
    {
        Supplier betaSupplier;
        await using (var beta = db.NewAppContext(db.BetaId))
        {
            betaSupplier = await beta.Suppliers.AsNoTracking().SingleAsync(s => s.Id == db.Beta.SupplierId);
        }

        await using var alpha = db.NewAppContext(db.AlphaId);
        betaSupplier.Block();
        alpha.Suppliers.Update(betaSupplier);
        await Assert.ThrowsAsync<TenantViolationException>(() => alpha.SaveChangesAsync());
    }

    [Fact]
    public async Task Price_change_appends_history_and_keeps_the_old_price()
    {
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var item = await alpha.SupplierProducts.Include(p => p.PriceHistory).SingleAsync(p => p.Id == db.Alpha.SupplierProductId);
            item.ChangePrice(12.5m, "SAR", DateTime.UtcNow, PriceSource.Manual, null);
            await alpha.SaveChangesAsync();
        }

        await using var check = db.NewAppContext(db.AlphaId);
        var prices = await check.SupplierPriceHistory
            .Where(h => h.SupplierProductId == db.Alpha.SupplierProductId)
            .OrderBy(h => h.EffectiveAt)
            .Select(h => h.UnitPrice)
            .ToListAsync();
        Assert.Equal(10m, prices.First());
        Assert.Equal(12.5m, prices.Last());
    }

    [Fact] // 10
    public async Task Composite_fk_rejects_an_Alpha_supplier_price_for_a_Beta_product()
    {
        var sql = """
            INSERT INTO supplier.SupplierProducts (Id, TenantId, SupplierId, ProductId, PurchaseUnitId, UnitPrice, CurrencyCode, IsPreferred, CreatedAt)
            VALUES (NEWID(), @mine, @mySupplier, @theirProduct, @myUnit, 1, 'SAR', 0, SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql,
            ("@mine", db.AlphaId), ("@mySupplier", db.Alpha.SupplierId), ("@theirProduct", db.Beta.ProductId), ("@myUnit", db.Alpha.UnitId)));
        Assert.Equal(547, ex.Number);
    }

    [Theory]
    [InlineData("UPDATE supplier.SupplierPriceHistory SET UnitPrice = 0 WHERE TenantId = @mine;")]
    [InlineData("DELETE FROM supplier.SupplierPriceHistory WHERE TenantId = @mine;")]
    public async Task Price_history_is_append_only_for_the_tenant_principal(string sql)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql, ("@mine", db.AlphaId)));
        Assert.Equal(229, ex.Number); // permission denied
    }

    [Fact]
    public async Task Only_one_preferred_supplier_per_product()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var secondSupplier = new Supplier("ALPHA-SUP-PREF", "Second source", "SAR");
        var first = await alpha.SupplierProducts.SingleAsync(p => p.Id == db.Alpha.SupplierProductId);
        var second = new SupplierProduct(secondSupplier.Id, db.Alpha.ProductId, db.Alpha.UnitId, 9m, "SAR", DateTime.UtcNow);
        alpha.Suppliers.Add(secondSupplier);
        alpha.SupplierProducts.Add(second);

        first.MarkPreferred();
        second.MarkPreferred();

        await Assert.ThrowsAsync<DbUpdateException>(() => alpha.SaveChangesAsync());
    }

    private async Task ExecuteAsTenantAsync(Guid sessionTenant, string sql, params (string Name, Guid Value)[] parameters)
    {
        await using var connection = new SqlConnection(db.TenantConnectionString);
        await connection.OpenAsync();
        await using (var set = new SqlCommand("EXEC sys.sp_set_session_context @key = N'TenantId', @value = @tid, @read_only = 1;", connection))
        {
            set.Parameters.Add(new SqlParameter("@tid", System.Data.SqlDbType.UniqueIdentifier) { Value = sessionTenant });
            await set.ExecuteNonQueryAsync();
        }
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }
}
