using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Persistence;
using SmartProcure.Persistence.Security;

namespace SmartProcure.Isolation.Tests;

// Numbers refer to the test plan in "Phase 2 Database Design & Multi-Tenancy", section 8.

[Collection(SqlServerCollection.Name)]
public sealed class EfCoreIsolationTests(SqlServerFixture db)
{
    [Fact] // 6
    public async Task Alpha_cannot_load_a_Beta_branch_through_ef_core()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var found = await alpha.Branches.FirstOrDefaultAsync(b => b.Id == db.BetaBranchId);
        Assert.Null(found);
    }

    [Fact] // 6, list variant
    public async Task Alpha_lists_only_its_own_branches()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var codes = await alpha.Branches.Select(b => b.Code).ToListAsync();
        Assert.NotEmpty(codes);
        Assert.All(codes, c => Assert.StartsWith("ALPHA", c, StringComparison.Ordinal));
    }

    [Fact] // 7
    public async Task Saving_a_Beta_entity_in_Alpha_scope_throws_and_writes_nothing()
    {
        Branch betaBranch;
        await using (var beta = db.NewAppContext(db.BetaId))
        {
            betaBranch = await beta.Branches.AsNoTracking().SingleAsync(b => b.Id == db.BetaBranchId);
        }

        await using var alpha = db.NewAppContext(db.AlphaId);
        betaBranch.Rename(TranslatedText.Of("en", "hijacked"));
        alpha.Branches.Update(betaBranch);

        await Assert.ThrowsAsync<TenantViolationException>(() => alpha.SaveChangesAsync());

        await using var check = db.NewAppContext(db.BetaId);
        var stored = await check.Branches.AsNoTracking().SingleAsync(b => b.Id == db.BetaBranchId);
        Assert.NotEqual("hijacked", stored.Name.Get("en"));
    }

    [Fact]
    public async Task New_rows_are_stamped_with_the_current_tenant()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var branch = new Branch("ALPHA-STAMP", TranslatedText.Of("en", "stamp test"));
        alpha.Branches.Add(branch);
        await alpha.SaveChangesAsync();
        Assert.Equal(db.AlphaId, branch.TenantId);
    }

    [Fact]
    public async Task Soft_deleted_branch_is_hidden_but_kept()
    {
        Guid id;
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var branch = new Branch("ALPHA-DEL", TranslatedText.Of("en", "to delete"));
            alpha.Branches.Add(branch);
            await alpha.SaveChangesAsync();
            id = branch.Id;
            alpha.Branches.Remove(branch);
            await alpha.SaveChangesAsync();
        }

        await using var check = db.NewAppContext(db.AlphaId);
        Assert.False(await check.Branches.AnyAsync(b => b.Id == id));
        var raw = await check.Branches.IgnoreQueryFilters([QueryFilters.SoftDelete]).SingleAsync(b => b.Id == id);
        Assert.True(raw.IsDeleted);
    }
}

[Collection(SqlServerCollection.Name)]
public sealed class SqlServerRlsTests(SqlServerFixture db)
{
    [Fact] // 8
    public async Task Raw_select_as_app_tenant_sees_only_the_session_tenant()
    {
        var tenants = await QueryAsync(db.AlphaId, "SELECT DISTINCT TenantId FROM org.Branches;");
        Assert.Equal(db.AlphaId, Assert.Single(tenants));
    }

    [Fact] // 9
    public async Task Raw_insert_for_another_tenant_is_blocked()
    {
        var sql = """
            INSERT INTO org.Branches (Id, TenantId, Code, Name, IsActive, IsDeleted, CreatedAt)
            VALUES (NEWID(), @other, 'RAW-X', N'{"en":"raw"}', 1, 0, SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(db.AlphaId, sql, ("@other", db.BetaId)));
        Assert.Equal(33504, ex.Number); // "The attempted operation failed because the target object has a block predicate conflict"
    }

    [Fact] // 10
    public async Task Composite_fk_rejects_a_reference_into_another_tenant()
    {
        var sql = """
            INSERT INTO org.Warehouses (Id, TenantId, Code, Name, BranchId, IsActive, IsDeleted, CreatedAt)
            VALUES (NEWID(), @mine, 'RAW-WH', N'{"en":"raw"}', @theirBranch, 1, 0, SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() =>
            ExecuteAsync(db.AlphaId, sql, ("@mine", db.AlphaId), ("@theirBranch", db.BetaBranchId)));
        Assert.Equal(547, ex.Number); // FOREIGN KEY constraint conflict
    }

    [Fact] // 11
    public async Task Connection_without_session_context_sees_no_rows()
    {
        var tenants = await QueryAsync(null, "SELECT DISTINCT TenantId FROM org.Branches;");
        Assert.Empty(tenants);
    }

    [Fact] // 12
    public async Task Every_tenant_table_has_one_filter_and_two_block_predicates()
    {
        await using var app = db.NewAppContext(null);
        var expected = TenantSecurityScriptGenerator.TenantTables(app.GetService<IDesignTimeModel>().Model)
            .Select(t => $"{t.Schema}.{t.Table}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var rows = new List<(string Table, int Filters, int Blocks)>();
        await using (var connection = new SqlConnection(db.AdminConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new SqlCommand("""
                SELECT s.name + '.' + o.name,
                       SUM(CASE WHEN p.predicate_type = 0 THEN 1 ELSE 0 END),
                       SUM(CASE WHEN p.predicate_type = 1 THEN 1 ELSE 0 END)
                FROM sys.security_predicates p
                JOIN sys.objects o ON o.object_id = p.target_object_id
                JOIN sys.schemas s ON s.schema_id = o.schema_id
                GROUP BY s.name, o.name;
                """, connection);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) rows.Add((reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2)));
        }

        var missing = expected.Except(rows.Select(r => r.Table), StringComparer.OrdinalIgnoreCase).ToList();
        Assert.True(missing.Count == 0, $"Tenant tables without RLS: {string.Join(", ", missing)}");
        Assert.All(rows, r => Assert.True(r.Filters == 1 && r.Blocks == 2, $"{r.Table}: {r.Filters} filter / {r.Blocks} block"));
    }

    private async Task<List<Guid>> QueryAsync(Guid? sessionTenant, string sql)
    {
        await using var connection = await OpenAsTenantAsync(sessionTenant);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var result = new List<Guid>();
        while (await reader.ReadAsync()) result.Add(reader.GetGuid(0));
        return result;
    }

    private async Task ExecuteAsync(Guid sessionTenant, string sql, params (string Name, Guid Value)[] parameters)
    {
        await using var connection = await OpenAsTenantAsync(sessionTenant);
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<SqlConnection> OpenAsTenantAsync(Guid? sessionTenant)
    {
        var connection = new SqlConnection(db.TenantConnectionString);
        await connection.OpenAsync();
        if (sessionTenant is { } tid)
        {
            await using var set = new SqlCommand("EXEC sys.sp_set_session_context @key = N'TenantId', @value = @tid, @read_only = 1;", connection);
            set.Parameters.Add(new SqlParameter("@tid", System.Data.SqlDbType.UniqueIdentifier) { Value = tid });
            await set.ExecuteNonQueryAsync();
        }
        return connection;
    }
}
