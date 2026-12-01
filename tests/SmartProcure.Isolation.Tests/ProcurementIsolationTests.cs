using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Procurement;

namespace SmartProcure.Isolation.Tests;

// Procurement schema (Phase 2 spec 4.6): requests, approvals and purchase orders.

[Collection(SqlServerCollection.Name)]
public sealed class ProcurementIsolationTests(SqlServerFixture db)
{
    [Fact] // 6
    public async Task Alpha_cannot_see_Beta_requests_orders_or_approval_tasks()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        Assert.Null(await alpha.Requests.FirstOrDefaultAsync(r => r.Id == db.BetaProcurement.RequestId));
        Assert.Null(await alpha.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == db.BetaProcurement.PurchaseOrderId));
        Assert.Null(await alpha.ApprovalInstances.FirstOrDefaultAsync(a => a.Id == db.BetaProcurement.ApprovalInstanceId));
        Assert.False(await alpha.ApprovalTasks.AnyAsync(t => t.AssigneeUserId == db.BetaProcurement.MemberId));
    }

    [Fact] // 7
    public async Task Approving_a_Beta_request_in_Alpha_scope_throws()
    {
        Request betaRequest;
        await using (var beta = db.NewAppContext(db.BetaId))
        {
            betaRequest = await beta.Requests.AsNoTracking().SingleAsync(r => r.Id == db.BetaProcurement.RequestId);
        }

        await using var alpha = db.NewAppContext(db.AlphaId);
        betaRequest.Approve(DateTime.UtcNow);
        alpha.Requests.Update(betaRequest);
        await Assert.ThrowsAsync<TenantViolationException>(() => alpha.SaveChangesAsync());
    }

    [Fact]
    public async Task Same_document_number_in_two_tenants_but_never_twice_in_one()
    {
        await using (var check = db.NewAppContext(db.AlphaId))
        {
            Assert.Equal("REQ-0001", (await check.Requests.SingleAsync(r => r.Id == db.AlphaProcurement.RequestId)).Number);
        }
        await using (var check = db.NewAppContext(db.BetaId))
        {
            Assert.Equal("REQ-0001", (await check.Requests.SingleAsync(r => r.Id == db.BetaProcurement.RequestId)).Number);
        }

        await using var alpha = db.NewAppContext(db.AlphaId);
        var original = await alpha.Requests.SingleAsync(r => r.Id == db.AlphaProcurement.RequestId);
        var duplicate = new Request(original.RequestTypeVersionId, original.RequesterId, original.BranchId, "SAR", 1m);
        duplicate.AddLine(null, "Cleaning service", db.Alpha.UnitId, 1m, 1m);
        duplicate.Submit("REQ-0001", DateTime.UtcNow);
        alpha.Requests.Add(duplicate);
        await Assert.ThrowsAsync<DbUpdateException>(() => alpha.SaveChangesAsync());
    }

    [Fact]
    public async Task Only_one_running_approval_per_subject()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        var running = await alpha.ApprovalInstances.SingleAsync(a => a.Id == db.AlphaProcurement.ApprovalInstanceId);
        var second = new ApprovalInstance(ApprovalSubjectType.Request, db.AlphaProcurement.RequestId, running.WorkflowVersionId, 2, [1], DateTime.UtcNow);
        alpha.ApprovalInstances.Add(second);
        await Assert.ThrowsAsync<DbUpdateException>(() => alpha.SaveChangesAsync());
    }

    [Fact]
    public async Task Purchase_order_totals_and_receipts_round_trip()
    {
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var order = await alpha.PurchaseOrders.Include(o => o.Lines).SingleAsync(o => o.Id == db.AlphaProcurement.PurchaseOrderId);
            Assert.Equal(45m, order.Subtotal);
            Assert.Equal(6.75m, order.TaxTotal);
            Assert.Equal(51.75m, order.Total);

            order.RecordReceipt(1, 40m);
            await alpha.SaveChangesAsync();
        }

        await using var check = db.NewAppContext(db.AlphaId);
        var saved = await check.PurchaseOrders.Include(o => o.Lines).SingleAsync(o => o.Id == db.AlphaProcurement.PurchaseOrderId);
        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, saved.Status);
        Assert.Equal(60m, saved.Lines[0].OutstandingBaseQty);
    }

    [Fact] // 10
    public async Task Composite_fk_rejects_an_Alpha_po_line_for_a_Beta_request_line()
    {
        var sql = """
            INSERT INTO procurement.PurchaseOrderLines
                (Id, TenantId, PurchaseOrderId, [LineNo], RequestLineId, Description, PurchaseUnitId, OrderedQty, FactorToBase,
                 OrderedBaseQty, UnitPrice, DiscountPercent, TaxPercent, LineTotal, ReceivedBaseQty, CancelledBaseQty, CreatedAt)
            VALUES (NEWID(), @tenant, @myOrder, 99, @theirLine, N'x', @myUnit, 1, 1, 1, 1, 0, 0, 1, 0, 0, SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql,
            ("@tenant", db.AlphaId), ("@myOrder", db.AlphaProcurement.PurchaseOrderId),
            ("@theirLine", db.BetaProcurement.RequestLineId), ("@myUnit", db.Alpha.UnitId)));
        Assert.Equal(547, ex.Number);
    }

    [Theory]
    [InlineData("UPDATE procurement.ApprovalActions SET Comment = N'edited' WHERE TenantId = @tenant;")]
    [InlineData("DELETE FROM procurement.ApprovalActions WHERE TenantId = @tenant;")]
    public async Task Approval_log_is_append_only_for_the_tenant_principal(string sql)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql, ("@tenant", db.AlphaId)));
        Assert.Equal(229, ex.Number);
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
