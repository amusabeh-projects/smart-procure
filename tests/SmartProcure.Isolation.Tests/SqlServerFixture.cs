using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Platform;
using SmartProcure.Domain.Identity;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Processes;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Suppliers;
using SmartProcure.Infrastructure.Tenancy;
using SmartProcure.Persistence;
using SmartProcure.Persistence.Interceptors;
using SmartProcure.Persistence.Inventory;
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
    public string PlatformConnectionString { get; private set; } = "";

    public Guid AlphaId { get; } = SequentialGuid.NewGuid();
    public Guid BetaId { get; } = SequentialGuid.NewGuid();
    public Guid AlphaBranchId { get; private set; }
    public Guid BetaBranchId { get; private set; }

    /// <summary>Per-tenant seed: one unit, category, product, supplier (with a contact) and supplier price.</summary>
    public TenantSeed Alpha { get; private set; } = null!;
    public TenantSeed Beta { get; private set; } = null!;

    public sealed record TenantSeed(Guid UnitId, Guid ProductId, Guid SupplierId, Guid SupplierProductId);

    /// <summary>Per-tenant seed: a published one-stage workflow and a published request type using it.</summary>
    public ProcessSeed AlphaProcess { get; private set; } = null!;
    public ProcessSeed BetaProcess { get; private set; } = null!;

    public sealed record ProcessSeed(Guid WorkflowVersionId, Guid StageId, Guid RequestTypeId, Guid RequestTypeVersionId);

    /// <summary>Per-tenant seed: a member, a submitted request in approval and an issued PO for its line.</summary>
    public ProcurementSeed AlphaProcurement { get; private set; } = null!;
    public ProcurementSeed BetaProcurement { get; private set; } = null!;

    public sealed record ProcurementSeed(Guid MemberId, Guid RequestId, Guid RequestLineId, Guid ApprovalInstanceId,
        Guid StageInstanceId, Guid PurchaseOrderId, Guid PurchaseOrderLineId);

    /// <summary>Per-tenant seed: a warehouse, and a second issued PO whose 50 units were received and posted to stock.</summary>
    public InventorySeed AlphaInventory { get; private set; } = null!;
    public InventorySeed BetaInventory { get; private set; } = null!;

    public sealed record InventorySeed(Guid WarehouseId, Guid PurchaseOrderId, Guid GoodsReceiptId, Guid BalanceId);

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
        PlatformConnectionString = new SqlConnectionStringBuilder(AdminConnectionString)
        {
            UserID = "app_platform",
            Password = PlatformPassword,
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
        await ExecuteBatchesAsync(AdminConnectionString, TenantSecurityScriptGenerator.AllSecurityBatches());
        await CreatePrincipalsAsync();
        await SeedAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public PlatformDbContext NewPlatformContext(string? connectionString = null) =>
        new(new DbContextOptionsBuilder<PlatformDbContext>().UseSqlServer(connectionString ?? AdminConnectionString).Options);

    /// <summary>An AppDbContext wired exactly like production: audit, write guard, session context.</summary>
    public AppDbContext NewAppContext(Guid? tenantId, string? connectionString = null, bool retryOnFailure = false)
    {
        var tenant = new TenantContext();
        if (tenantId is { } id) tenant.SetTenant(id, TenantState.Active);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString ?? AdminConnectionString, sql =>
            {
                if (retryOnFailure) sql.EnableRetryOnFailure(maxRetryCount: 3); // as in production
            })
            .AddInterceptors(
                new AuditStampInterceptor(new TestUser(), new TestClock()),
                new DomainEventsInterceptor(tenant, new TestUser()),
                new AuditInterceptor(new TestUser(), new TestClock()),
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
        Alpha = await SeedCatalogAndSuppliersAsync(AlphaId, "ALPHA");
        Beta = await SeedCatalogAndSuppliersAsync(BetaId, "BETA");
        AlphaProcess = await SeedProcessAsync(AlphaId, "ALPHA");
        BetaProcess = await SeedProcessAsync(BetaId, "BETA");
        AlphaProcurement = await SeedProcurementAsync(AlphaId, "alpha", AlphaBranchId, Alpha, AlphaProcess);
        BetaProcurement = await SeedProcurementAsync(BetaId, "beta", BetaBranchId, Beta, BetaProcess);
        AlphaInventory = await SeedInventoryAsync(AlphaId, AlphaBranchId, Alpha);
        BetaInventory = await SeedInventoryAsync(BetaId, BetaBranchId, Beta);
    }

    /// <summary>The stock posting service on its own context, wired like production.</summary>
    public (AppDbContext Db, InventoryPostingService Posting) NewPostingService(Guid tenantId)
    {
        var tenant = new TenantContext();
        tenant.SetTenant(tenantId, TenantState.Active);
        var context = NewAppContext(tenantId, retryOnFailure: true);
        return (context, new InventoryPostingService(context, tenant, new TestUser(), new TestClock()));
    }

    private async Task<InventorySeed> SeedInventoryAsync(Guid tenantId, Guid branchId, TenantSeed catalog)
    {
        Guid warehouseId, orderId, receiptId;
        await using (var db = NewAppContext(tenantId))
        {
            warehouseId = await db.Warehouses.Select(w => w.Id).FirstAsync();
            var order = new PurchaseOrder(catalog.SupplierId, branchId, "SAR", 1m);
            var orderLine = order.AddLine(catalog.ProductId, null, "Stock seed", catalog.UnitId, 50m, 1m, 2m);
            order.Issue("PO-INV-0001", DateTime.UtcNow);
            var receipt = new GoodsReceipt(order.Id, warehouseId, DateTime.UtcNow, "DN-1");
            receipt.AddLine(orderLine.Id, catalog.ProductId, catalog.UnitId, 1m, 50m, 50m, 0m, 0m);
            db.PurchaseOrders.Add(order);
            db.GoodsReceipts.Add(receipt);
            await db.SaveChangesAsync();
            (orderId, receiptId) = (order.Id, receipt.Id);
        }

        var (context, posting) = NewPostingService(tenantId);
        await using (context)
        {
            await posting.PostGoodsReceiptAsync(receiptId, "GRN-0001");
            var balanceId = await context.InventoryBalances
                .Where(b => b.ProductId == catalog.ProductId && b.WarehouseId == warehouseId)
                .Select(b => b.Id).SingleAsync();
            return new InventorySeed(warehouseId, orderId, receiptId, balanceId);
        }
    }

    private async Task<ProcurementSeed> SeedProcurementAsync(Guid tenantId, string prefix, Guid branchId, TenantSeed catalog, ProcessSeed process)
    {
        var account = new UserAccount($"{prefix}.buyer@example.com", "not-a-real-hash", "en");
        await using (var platform = NewPlatformContext())
        {
            platform.UserAccounts.Add(account);
            await platform.SaveChangesAsync();
        }

        await using var db = NewAppContext(tenantId);
        var member = new OrganizationUser(account.Id, $"{prefix} buyer");
        member.Activate();
        db.OrganizationUsers.Add(member);

        // Request with one line, submitted (both tenants use number REQ-0001: numbers are unique per tenant only).
        var request = new Request(process.RequestTypeVersionId, member.Id, branchId, "SAR", 1m);
        var line = request.AddLine(catalog.ProductId, "Paper cups", catalog.UnitId, 100m, 1m, estimatedUnitPrice: 0.5m);
        request.Submit("REQ-0001", DateTime.UtcNow);
        request.StartApproval();
        db.Requests.Add(request);

        // Its approval: stage 1 active, a task for the member, and one comment in the action log.
        var approval = new ApprovalInstance(ApprovalSubjectType.Request, request.Id, process.WorkflowVersionId, 1, [1], DateTime.UtcNow);
        var stage = approval.ActivateStage(1, DateTime.UtcNow, DateTime.UtcNow.AddHours(24));
        approval.AssignTask(1, member.Id, null, DateTime.UtcNow);
        approval.RecordAction(1, member.Id, null, ApprovalActionType.Comment, "Looks fine", DateTime.UtcNow);
        db.ApprovalInstances.Add(approval);

        // An issued PO for the request line.
        var order = new PurchaseOrder(catalog.SupplierId, branchId, "SAR", 1m);
        var orderLine = order.AddLine(catalog.ProductId, line.Id, "Paper cups", catalog.UnitId, 100m, 1m, 0.45m, taxPercent: 15m);
        order.Issue("PO-0001", DateTime.UtcNow);
        db.PurchaseOrders.Add(order);

        await db.SaveChangesAsync();
        return new ProcurementSeed(member.Id, request.Id, line.Id, approval.Id, stage.Id, order.Id, orderLine.Id);
    }

    private async Task<ProcessSeed> SeedProcessAsync(Guid tenantId, string prefix)
    {
        await using var db = NewAppContext(tenantId);

        // 1. Draft workflow with one stage (approver: requester's manager), saved as a draft.
        var definition = new WorkflowDefinition($"{prefix}-WF", TranslatedText.Of("en", "Standard approval"), WorkflowAppliesTo.Request);
        var workflow = new WorkflowVersion(definition.Id, 1);
        var stage = workflow.AddStage(TranslatedText.Of("en", "Manager"), StageMode.Sequential);
        workflow.AddApprover(1, ApproverRuleType.RequesterManager);
        db.WorkflowDefinitions.Add(definition);
        db.WorkflowVersions.Add(workflow);
        await db.SaveChangesAsync();

        // 2. Publish in its own save (the triggers refuse stage rows under a published version).
        workflow.Publish(DateTime.UtcNow);
        await db.SaveChangesAsync();

        // 3. Request type with a draft version, then publish it and make it current.
        var requestType = new RequestType($"{prefix}-SUPPLY", TranslatedText.Of("en", "Supply request"));
        var version = new RequestTypeVersion(requestType.Id, 1, RequestTypeBehavior.Purchase, workflow.Id, "REQ");
        db.RequestTypes.Add(requestType);
        db.RequestTypeVersions.Add(version);
        await db.SaveChangesAsync();

        version.Publish(workflow, DateTime.UtcNow);
        requestType.UseVersion(version);
        await db.SaveChangesAsync();

        return new ProcessSeed(workflow.Id, stage.Id, requestType.Id, version.Id);
    }

    private async Task<TenantSeed> SeedCatalogAndSuppliersAsync(Guid tenantId, string prefix)
    {
        await using var db = NewAppContext(tenantId);
        var unit = new UnitOfMeasure($"{prefix}-PCS", TranslatedText.Of("en", "Piece"), UnitDimension.Count, isSystemCopy: true);
        var category = new ProductCategory($"{prefix}-GEN", TranslatedText.Of("en", "General"), parent: null);
        var product = new Product($"{prefix}-SKU1", TranslatedText.Of("en", $"{prefix} product"), category.Id, unit.Id, ProductType.Stock);
        var supplier = new Supplier($"{prefix}-SUP1", $"{prefix} Supplies", "SAR");
        supplier.AddContact("Sales desk", "sales@example.com", null, "Sales", isPrimary: true);
        var supplierProduct = new SupplierProduct(supplier.Id, product.Id, unit.Id, 10m, "SAR", DateTime.UtcNow);

        db.UnitsOfMeasure.Add(unit);
        db.ProductCategories.Add(category);
        db.Products.Add(product);
        db.Suppliers.Add(supplier);
        db.SupplierProducts.Add(supplierProduct);
        await db.SaveChangesAsync();

        return new TenantSeed(unit.Id, product.Id, supplier.Id, supplierProduct.Id);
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
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::supplier TO app_tenant;",
            "DENY UPDATE, DELETE ON supplier.SupplierPriceHistory TO app_tenant;", // append-only
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::process TO app_tenant;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::procurement TO app_tenant;",
            "DENY UPDATE, DELETE ON procurement.ApprovalActions TO app_tenant;", // append-only
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::inventory TO app_tenant;",
            "DENY UPDATE, DELETE ON inventory.InventoryTransactions TO app_tenant;", // append-only
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::common TO app_tenant;",
            "DENY UPDATE, DELETE ON common.AuditLogs TO app_tenant;", // append-only
            "DENY UPDATE, DELETE ON common.BusinessEvents TO app_tenant;", // append-only
            "DENY UPDATE, DELETE ON common.DocumentSnapshots TO app_tenant;", // append-only
            "DENY SELECT, UPDATE, DELETE ON common.OutboxMessages TO app_tenant;", // insert only
            "DENY SELECT, INSERT, UPDATE, DELETE ON common.BackgroundJobRuns TO app_tenant;",
            "CREATE USER app_platform FOR LOGIN app_platform;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::platform TO app_platform;",
            "GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[identity] TO app_platform;",
            "GRANT SELECT ON SCHEMA::ref TO app_platform;",
            "GRANT SELECT ON SCHEMA::org TO app_platform;",
            "GRANT SELECT ON SCHEMA::catalog TO app_platform;",
            "GRANT SELECT ON SCHEMA::supplier TO app_platform;",
            "GRANT SELECT ON SCHEMA::process TO app_platform;",
            "GRANT SELECT ON SCHEMA::procurement TO app_platform;",
            "GRANT SELECT ON SCHEMA::inventory TO app_platform;",
            "GRANT SELECT ON SCHEMA::common TO app_platform;",
            "GRANT INSERT, UPDATE ON common.OutboxMessages TO app_platform;",
            "GRANT INSERT, UPDATE ON common.BackgroundJobRuns TO app_platform;",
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
