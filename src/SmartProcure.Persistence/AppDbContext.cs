using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SmartProcure.Application.Abstractions;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Shared;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Processes;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Suppliers;
using SmartProcure.Persistence.Configurations.App;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence;

/// <summary>
/// Tenant-scoped context. Every ITenantOwned entity gets a named tenant filter, a (TenantId, Id)
/// alternate key for composite foreign keys, and — if soft-deletable — a named soft-delete filter.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant)
    : DbContext(options), IAppDbContext
{
    public const string MigrationsHistoryTable = "__AppMigrationsHistory";

    // Read inside query filters. EF Core parameterizes DbContext members, so the cached model is
    // shared across tenants and each query gets the current tenant's value.
    private Guid? CurrentTenantId => tenant.TenantId;

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationSetting> OrganizationSettings => Set<OrganizationSetting>();
    public DbSet<TenantModule> TenantModules => Set<TenantModule>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseLocation> WarehouseLocations => Set<WarehouseLocation>();
    public DbSet<OrganizationUser> OrganizationUsers => Set<OrganizationUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<ApprovalDelegation> ApprovalDelegations => Set<ApprovalDelegation>();

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductAttributeDefinition> ProductAttributeDefinitions => Set<ProductAttributeDefinition>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();

    public DbSet<PaymentTerm> PaymentTerms => Set<PaymentTerm>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierContact> SupplierContacts => Set<SupplierContact>();
    public DbSet<SupplierDocument> SupplierDocuments => Set<SupplierDocument>();
    public DbSet<SupplierProduct> SupplierProducts => Set<SupplierProduct>();
    public DbSet<SupplierPriceHistoryEntry> SupplierPriceHistory => Set<SupplierPriceHistoryEntry>();

    public DbSet<RequestType> RequestTypes => Set<RequestType>();
    public DbSet<RequestTypeVersion> RequestTypeVersions => Set<RequestTypeVersion>();
    public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowVersion> WorkflowVersions => Set<WorkflowVersion>();
    public DbSet<WorkflowStage> WorkflowStages => Set<WorkflowStage>();
    public DbSet<StageApproverRule> StageApproverRules => Set<StageApproverRule>();
    public DbSet<StageCondition> StageConditions => Set<StageCondition>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<DocumentSequence> DocumentSequences => Set<DocumentSequence>();

    public DbSet<Request> Requests => Set<Request>();
    public DbSet<RequestLine> RequestLines => Set<RequestLine>();
    public DbSet<ApprovalInstance> ApprovalInstances => Set<ApprovalInstance>();
    public DbSet<ApprovalStageInstance> ApprovalStageInstances => Set<ApprovalStageInstance>();
    public DbSet<ApprovalTask> ApprovalTasks => Set<ApprovalTask>();
    public DbSet<ApprovalAction> ApprovalActions => Set<ApprovalAction>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<PurchaseOrderRevision> PurchaseOrderRevisions => Set<PurchaseOrderRevision>();

    public DbSet<InventoryBalance> InventoryBalances => Set<InventoryBalance>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferLine> StockTransferLines => Set<StockTransferLine>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentLine> StockAdjustmentLines => Set<StockAdjustmentLine>();
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    public DbSet<StockCountLine> StockCountLines => Set<StockCountLine>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<ReorderSuggestion> ReorderSuggestions => Set<ReorderSuggestion>();

    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationRule> NotificationRules => Set<NotificationRule>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<BusinessEvent> BusinessEvents => Set<BusinessEvent>();
    public DbSet<DocumentSnapshot> DocumentSnapshots => Set<DocumentSnapshot>();

    // Not tenant-filtered and not on IAppDbContext: written by interceptors, processed as app_platform.
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<BackgroundJobRun> BackgroundJobRuns => Set<BackgroundJobRun>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        SharedConventions.Apply(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Only the tenant-side configurations; platform tables belong to PlatformDbContext.
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly,
            t => t.Namespace == typeof(OrganizationConfigurations).Namespace);

        var applyTenantRules = typeof(AppDbContext).GetMethod(nameof(ApplyTenantRules), BindingFlags.NonPublic | BindingFlags.Instance)!;
        var applySoftDelete = typeof(AppDbContext).GetMethod(nameof(ApplySoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Static)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            var clr = entityType.ClrType;
            if (typeof(ITenantOwned).IsAssignableFrom(clr))
            {
                applyTenantRules.MakeGenericMethod(clr).Invoke(this, [modelBuilder]);
            }
            if (typeof(ISoftDeletable).IsAssignableFrom(clr))
            {
                applySoftDelete.MakeGenericMethod(clr).Invoke(null, [modelBuilder]);
            }
        }
    }

    private void ApplyTenantRules<T>(ModelBuilder modelBuilder) where T : class, ITenantOwned
    {
        var entity = modelBuilder.Entity<T>();
        entity.Property<Guid>(nameof(ITenantOwned.TenantId)).IsRequired();
        entity.HasAlternateKey(nameof(ITenantOwned.TenantId), nameof(Entity.Id));
        // EF.Property keeps the expression translatable for any T (no interface member access).
        entity.HasQueryFilter(QueryFilters.Tenant, e => EF.Property<Guid>(e, nameof(ITenantOwned.TenantId)) == CurrentTenantId);

        if (typeof(AggregateRoot).IsAssignableFrom(typeof(T)))
        {
            entity.Property<byte[]>(nameof(AggregateRoot.RowVersion)).IsRowVersion();
        }
    }

    private static void ApplySoftDeleteFilter<T>(ModelBuilder modelBuilder) where T : class, ISoftDeletable
    {
        modelBuilder.Entity<T>().HasQueryFilter(QueryFilters.SoftDelete, e => !EF.Property<bool>(e, nameof(ISoftDeletable.IsDeleted)));
    }
}
