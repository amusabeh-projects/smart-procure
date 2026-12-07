using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Shared;
using SmartProcure.Infrastructure.Tenancy;
using SmartProcure.Persistence.Outbox;

namespace SmartProcure.Isolation.Tests;

// common schema (Phase 2 spec 4.8 and section 6): attachments, notifications, the three history
// tables, the AuditInterceptor, domain events and the outbox processor (test 13: background work).

[Collection(SqlServerCollection.Name)]
public sealed class CommonIsolationTests(SqlServerFixture db)
{
    [Fact] // 6
    public async Task Alpha_cannot_see_Beta_attachments_audit_rows_or_events()
    {
        var betaAttachment = await AddAttachmentAsync(db.BetaId);
        await using var alpha = db.NewAppContext(db.AlphaId);
        Assert.Null(await alpha.Attachments.FirstOrDefaultAsync(a => a.Id == betaAttachment));
        Assert.False(await alpha.AuditLogs.AnyAsync(l => l.EntityId == db.Beta.ProductId));
        Assert.False(await alpha.BusinessEvents.AnyAsync(e => e.SubjectId == db.BetaProcurement.PurchaseOrderId));
        Assert.True(await alpha.AuditLogs.AnyAsync(l => l.EntityId == db.Alpha.ProductId)); // its own history is there
    }

    [Fact]
    public async Task An_attachment_path_outside_the_tenant_folder_is_rejected_by_the_database()
    {
        await using var alpha = db.NewAppContext(db.AlphaId);
        alpha.Attachments.Add(new Attachment("Product", db.Alpha.ProductId, "photo.jpg", "image/jpeg", 10, new byte[32],
            $"tenants/{db.BetaId}/products/photo.jpg", null));
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => alpha.SaveChangesAsync());
        Assert.Contains("CK_Attachments_BlobPath", ex.InnerException!.Message);
    }

    [Theory]
    [InlineData("UPDATE common.AuditLogs SET Changes = '{}' WHERE TenantId = @mine;")]
    [InlineData("DELETE FROM common.AuditLogs WHERE TenantId = @mine;")]
    [InlineData("UPDATE common.BusinessEvents SET EventType = 'X' WHERE TenantId = @mine;")]
    [InlineData("DELETE FROM common.BusinessEvents WHERE TenantId = @mine;")]
    [InlineData("DELETE FROM common.DocumentSnapshots WHERE TenantId = @mine;")]
    [InlineData("SELECT * FROM common.OutboxMessages;")]
    [InlineData("SELECT * FROM common.BackgroundJobRuns;")]
    public async Task History_is_append_only_and_the_outbox_is_write_only_for_the_tenant_principal(string sql)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql, ("@mine", db.AlphaId)));
        Assert.Equal(229, ex.Number); // permission denied
    }

    [Fact] // 10
    public async Task Composite_fk_rejects_an_Alpha_notification_for_a_Beta_user()
    {
        Guid betaUser;
        await using (var beta = db.NewAppContext(db.BetaId))
        {
            betaUser = await beta.OrganizationUsers.Select(u => u.Id).FirstAsync();
        }
        var sql = """
            INSERT INTO common.Notifications (Id, TenantId, RecipientUserId, Type, TitleKey, Payload, CreatedAt)
            VALUES (NEWID(), @mine, @theirUser, 'test', 'test.title', '{}', SYSUTCDATETIME());
            """;
        var ex = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsTenantAsync(db.AlphaId, sql, ("@mine", db.AlphaId), ("@theirUser", betaUser)));
        Assert.Equal(547, ex.Number);
    }

    [Fact]
    public async Task Audit_rows_record_creates_changed_fields_and_soft_deletes()
    {
        Guid productId;
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var categoryId = await alpha.ProductCategories.Select(c => c.Id).FirstAsync();
            var product = new Product($"AUD-{Guid.NewGuid():N}"[..24], TranslatedText.Of("en", "Audited"), categoryId, db.Alpha.UnitId, ProductType.Stock);
            alpha.Products.Add(product);
            await alpha.SaveChangesAsync();
            productId = product.Id;

            product.SetStockRules(5m, 20m);
            await alpha.SaveChangesAsync();
        }

        Guid branchId; // a soft delete (a product would cascade to its unit conversions, so use a branch)
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var branch = new Branch($"AUD-{Guid.NewGuid():N}"[..20], TranslatedText.Of("en", "Audited branch"));
            alpha.Branches.Add(branch);
            await alpha.SaveChangesAsync();
            branchId = branch.Id;
            alpha.Branches.Remove(branch);
            await alpha.SaveChangesAsync();
        }

        await using var check = db.NewAppContext(db.AlphaId);
        var logs = await check.AuditLogs.Where(l => l.EntityId == productId).OrderBy(l => l.Action).ToListAsync();
        Assert.Equal(new[] { AuditAction.Create, AuditAction.Update }, logs.Select(l => l.Action));
        Assert.All(logs, l => Assert.Equal(nameof(Product), l.EntityType));

        var created = JsonDocument.Parse(logs[0].Changes).RootElement;
        Assert.Equal("Audited", JsonDocument.Parse(created.GetProperty("Name").GetProperty("new").GetString()!).RootElement.GetProperty("en").GetString());
        Assert.False(created.TryGetProperty("TenantId", out _));

        var updated = JsonDocument.Parse(logs[1].Changes).RootElement;
        Assert.Equal(new[] { "MinStock", "ReorderQty" }, updated.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("MinStock").GetProperty("old").ValueKind);
        Assert.Equal(5m, updated.GetProperty("MinStock").GetProperty("new").GetDecimal());

        var branchLogs = await check.AuditLogs.Where(l => l.EntityId == branchId).OrderBy(l => l.Action).ToListAsync();
        Assert.Equal(new[] { AuditAction.Create, AuditAction.SoftDelete }, branchLogs.Select(l => l.Action));
        var deleted = JsonDocument.Parse(branchLogs[1].Changes).RootElement;
        Assert.Equal(new[] { "IsDeleted" }, deleted.EnumerateObject().Select(p => p.Name)); // stamps are not repeated
        Assert.True(deleted.GetProperty("IsDeleted").GetProperty("new").GetBoolean());
    }

    [Fact]
    public async Task Issuing_a_po_writes_a_business_event_and_an_outbox_message_through_app_tenant()
    {
        Guid orderId;
        // As app_tenant: proves the outbox insert needs no SELECT permission (no OUTPUT clause).
        await using (var alpha = db.NewAppContext(db.AlphaId, db.TenantConnectionString))
        {
            var order = new PurchaseOrder(db.Alpha.SupplierId, db.AlphaBranchId, "SAR", 1m);
            order.AddLine(db.Alpha.ProductId, null, "Event test", db.Alpha.UnitId, 1m, 1m, 1m);
            order.Issue($"PO-EVT-{Guid.NewGuid():N}"[..20], DateTime.UtcNow);
            alpha.PurchaseOrders.Add(order);
            await alpha.SaveChangesAsync();
            orderId = order.Id;
            Assert.Empty(order.DomainEvents); // moved to the outbox
        }

        await using (var alpha = db.NewAppContext(db.AlphaId, db.TenantConnectionString))
        {
            var businessEvent = await alpha.BusinessEvents.SingleAsync(e => e.SubjectId == orderId);
            Assert.Equal("PoIssued", businessEvent.EventType);
            Assert.Equal(nameof(PurchaseOrder), businessEvent.SubjectType);
        }

        await using var admin = db.NewAppContext(db.AlphaId);
        var message = await admin.OutboxMessages.SingleAsync(m => m.Payload.Contains(orderId.ToString()));
        Assert.Equal("PoIssued", message.Type);
        Assert.Equal(db.AlphaId, message.TenantId);
    }

    [Fact] // 13
    public async Task Outbox_processor_delivers_with_the_message_tenant_set_and_retries_failures()
    {
        var type = $"Test.{Guid.NewGuid():N}";
        Guid okId, failId;
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            var ok = new OutboxMessage(db.AlphaId, type, """{"n":1}""", DateTime.UtcNow);
            var fail = new OutboxMessage(db.BetaId, type + ".Boom", """{"n":2}""", DateTime.UtcNow);
            alpha.OutboxMessages.AddRange(ok, fail);
            await alpha.SaveChangesAsync();
            (okId, failId) = (ok.Id, fail.Id);
        }

        var handler = new RecordingHandler(type);
        var services = new ServiceCollection();
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantContextSetter>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantDirectory, ActiveTenants>();
        services.AddScoped<IOutboxHandler>(sp => new ScopedHandler(handler, sp.GetRequiredService<ITenantContext>()));
        await using var provider = services.BuildServiceProvider();

        // As app_platform, the principal the worker uses in production.
        await using (var platform = db.NewPlatformContext(db.PlatformConnectionString))
        {
            var processor = new OutboxProcessor(platform, provider.GetRequiredService<IServiceScopeFactory>(), new UtcClock());
            // Drains everything due (other tests' messages too); the failed one is backed off, so the loop ends.
            while (await processor.ProcessBatchAsync(100, CancellationToken.None) > 0)
            {
            }
        }

        Assert.Equal(new Guid?[] { db.AlphaId }, handler.Seen.Where(s => s.MessageId == okId).Select(s => s.ScopeTenant));
        Assert.Contains(handler.Seen, s => s.MessageId == failId && s.ScopeTenant == db.BetaId);

        await using var admin = db.NewAppContext(db.AlphaId);
        var delivered = await admin.OutboxMessages.AsNoTracking().SingleAsync(m => m.Id == okId);
        Assert.NotNull(delivered.ProcessedAt);
        Assert.Equal(1, delivered.Attempts);

        var failed = await admin.OutboxMessages.AsNoTracking().SingleAsync(m => m.Id == failId);
        Assert.Null(failed.ProcessedAt);
        Assert.Equal(1, failed.Attempts);
        Assert.Contains("boom", failed.Error!);
        Assert.True(failed.NextAttemptAt > DateTime.UtcNow.AddSeconds(10)); // backed off, not retried at once

        Assert.True(await admin.BackgroundJobRuns.AnyAsync(r => r.JobName == OutboxProcessor.JobName && r.Status == JobRunStatus.Failed));
    }

    [Fact]
    public async Task Document_snapshots_are_versioned_and_hashed()
    {
        var documentId = Guid.NewGuid();
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            alpha.DocumentSnapshots.Add(new DocumentSnapshot("PurchaseOrder", documentId, 1, """{"total":10}""", DateTime.UtcNow));
            await alpha.SaveChangesAsync();
        }
        await using (var alpha = db.NewAppContext(db.AlphaId))
        {
            Assert.True((await alpha.DocumentSnapshots.SingleAsync(s => s.DocumentId == documentId)).IsIntact);
            alpha.DocumentSnapshots.Add(new DocumentSnapshot("PurchaseOrder", documentId, 1, """{"total":11}""", DateTime.UtcNow));
            await Assert.ThrowsAsync<DbUpdateException>(() => alpha.SaveChangesAsync()); // same version twice
        }
    }

    private async Task<Guid> AddAttachmentAsync(Guid tenantId)
    {
        await using var context = db.NewAppContext(tenantId);
        var attachment = new Attachment("Product", Guid.NewGuid(), "spec.pdf", "application/pdf", 1234, new byte[32],
            $"tenants/{tenantId}/products/spec.pdf", null);
        context.Attachments.Add(attachment);
        await context.SaveChangesAsync();
        return attachment.Id;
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
        await using var reader = await command.ExecuteReaderAsync();
    }

    private sealed class UtcClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    private sealed class ActiveTenants : ITenantDirectory
    {
        public Task<TenantInfo?> GetAsync(Guid tenantId, CancellationToken ct) =>
            Task.FromResult<TenantInfo?>(new TenantInfo(tenantId, "t", TenantState.Active, DeploymentMode.Shared, null));

        public void Invalidate(Guid tenantId) { }
    }

    private sealed class RecordingHandler(string type)
    {
        public List<(Guid MessageId, Guid? ScopeTenant)> Seen { get; } = [];

        public bool CanHandle(string messageType) => messageType.StartsWith(type, StringComparison.Ordinal);

        public void Handle(OutboxEnvelope message, Guid? scopeTenant)
        {
            Seen.Add((message.Id, scopeTenant));
            if (message.Type.EndsWith(".Boom", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("boom");
            }
        }
    }

    /// <summary>Resolved per message scope, so it sees the tenant the processor set for that message.</summary>
    private sealed class ScopedHandler(RecordingHandler inner, ITenantContext tenant) : IOutboxHandler
    {
        public bool CanHandle(string type) => inner.CanHandle(type);

        public Task HandleAsync(OutboxEnvelope message, CancellationToken ct)
        {
            inner.Handle(message, tenant.TenantId);
            return Task.CompletedTask;
        }
    }
}
