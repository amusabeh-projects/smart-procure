using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Processes;

namespace SmartProcure.Isolation.Tests;

// Process schema (Phase 2 spec 4.5): tenant isolation plus the database-level rule that published
// workflow and request type versions are immutable (tenant-rules.sql triggers).

[Collection(SqlServerCollection.Name)]
public sealed class ProcessIsolationTests(SqlServerFixture db)
{
    [Fact] // 6
    public async Task Alpha_cannot_see_Beta_request_types_or_workflows()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        Assert.Null(await alpha.RequestTypes.FirstOrDefaultAsync(t => t.Id == db.BetaProcess.RequestTypeId));
        Assert.Null(await alpha.RequestTypeVersions.FirstOrDefaultAsync(v => v.Id == db.BetaProcess.RequestTypeVersionId));
        Assert.Null(await alpha.WorkflowVersions.FirstOrDefaultAsync(v => v.Id == db.BetaProcess.WorkflowVersionId));
        Assert.False(await alpha.WorkflowStages.AnyAsync(s => s.Id == db.BetaProcess.StageId));
    }

    [Fact]
    public async Task Published_versions_load_with_their_behavior_and_stages()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var version = await alpha.RequestTypeVersions.SingleAsync(v => v.Id == db.AlphaProcess.RequestTypeVersionId);
        Assert.Equal(VersionStatus.Published, version.Status);
        Assert.Equal(RequestTypeBehavior.Purchase, version.Behavior);

        var workflow = await alpha.WorkflowVersions
            .Include(w => w.Stages).ThenInclude(s => s.ApproverRules)
            .SingleAsync(w => w.Id == db.AlphaProcess.WorkflowVersionId);
        var stage = Assert.Single(workflow.Stages);
        Assert.Equal(ApproverRuleType.RequesterManager, Assert.Single(stage.ApproverRules).RuleType);
    }

    [Theory]
    [InlineData("UPDATE process.WorkflowStages SET SlaHours = 5 WHERE Id = @stage;", 51003)]
    [InlineData("DELETE FROM process.StageApproverRules WHERE StageId = @stage;", 51004)]
    [InlineData("INSERT INTO process.StageApproverRules (Id, TenantId, StageId, RuleType, CreatedAt) VALUES (NEWID(), @tenant, @stage, 6, SYSUTCDATETIME());", 51004)]
    [InlineData("UPDATE process.WorkflowVersions SET ReturnBehavior = 2 WHERE Id = @workflow;", 51002)]
    [InlineData("UPDATE process.RequestTypeVersions SET NumberingSequenceKey = 'HACK' WHERE Id = @version;", 51001)]
    [InlineData("UPDATE process.RequestTypeVersions SET Status = 1 WHERE Id = @version;", 51001)]
    public async Task Database_refuses_changes_to_published_versions(string sql, int expectedError)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql,
            ("@tenant", db.AlphaId),
            ("@stage", db.AlphaProcess.StageId),
            ("@workflow", db.AlphaProcess.WorkflowVersionId),
            ("@version", db.AlphaProcess.RequestTypeVersionId)));
        Assert.Equal(expectedError, ex.Number);
    }

    [Fact]
    public async Task A_new_version_can_be_drafted_published_and_retired_through_ef()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var definitionId = await alpha.WorkflowVersions
            .Where(v => v.Id == db.AlphaProcess.WorkflowVersionId)
            .Select(v => v.WorkflowDefinitionId)
            .SingleAsync();

        var v2 = new WorkflowVersion(definitionId, 2);
        v2.AddStage(TranslatedText.Of("en", "Finance"), StageMode.ParallelNofM, requiredApprovals: 1, slaHours: 24);
        v2.AddApprover(1, ApproverRuleType.DepartmentHead);
        v2.SetCondition(1, """{"all":[{"field":"totalBase","op":"gte","value":5000}]}""");
        alpha.WorkflowVersions.Add(v2);
        await alpha.SaveChangesAsync(); // draft: stages, approvers and condition are accepted

        v2.Publish(DateTime.UtcNow);
        await alpha.SaveChangesAsync(); // Draft -> Published is allowed (and EF works with the triggers)

        v2.Retire();
        await alpha.SaveChangesAsync(); // Published -> Retired is allowed

        await using var check = db.NewAppContext(db.AlphaId);
        Assert.Equal(VersionStatus.Retired, (await check.WorkflowVersions.SingleAsync(v => v.Id == v2.Id)).Status);
    }

    [Fact] // 10
    public async Task Composite_fk_rejects_a_request_type_version_using_another_tenants_workflow()
    {
        var sql = """
            INSERT INTO process.RequestTypeVersions (Id, TenantId, RequestTypeId, VersionNo, Status, Behavior, WorkflowVersionId, NumberingSequenceKey, CreatedAt)
            VALUES (NEWID(), @tenant, @myType, 99, 1, N'{"NeedsItems":true}', @theirWorkflow, 'REQ', SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql,
            ("@tenant", db.AlphaId), ("@myType", db.AlphaProcess.RequestTypeId), ("@theirWorkflow", db.BetaProcess.WorkflowVersionId)));
        Assert.Equal(547, ex.Number);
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
        foreach (var (name, value) in parameters)
        {
            if (sql.Contains(name, StringComparison.Ordinal)) command.Parameters.AddWithValue(name, value);
        }
        await command.ExecuteNonQueryAsync();
    }
}
