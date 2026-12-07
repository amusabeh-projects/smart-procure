using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Shared;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Processes;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Suppliers;

namespace SmartProcure.Application.Abstractions;

/// <summary>
/// Tenant-scoped data access for handlers. Every set here is filtered to the current tenant.
/// Platform tables are deliberately absent: they live in PlatformDbContext.
/// </summary>
public interface IAppDbContext
{
    DbSet<Organization> Organizations { get; }
    DbSet<OrganizationSetting> OrganizationSettings { get; }
    DbSet<TenantModule> TenantModules { get; }
    DbSet<Branch> Branches { get; }
    DbSet<Department> Departments { get; }
    DbSet<CostCenter> CostCenters { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<WarehouseLocation> WarehouseLocations { get; }
    DbSet<OrganizationUser> OrganizationUsers { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRoleAssignment> UserRoleAssignments { get; }
    DbSet<ApprovalDelegation> ApprovalDelegations { get; }

    DbSet<ProductCategory> ProductCategories { get; }
    DbSet<UnitOfMeasure> UnitsOfMeasure { get; }
    DbSet<Brand> Brands { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductAttributeDefinition> ProductAttributeDefinitions { get; }
    DbSet<ProductAttributeValue> ProductAttributeValues { get; }

    DbSet<PaymentTerm> PaymentTerms { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<SupplierContact> SupplierContacts { get; }
    DbSet<SupplierDocument> SupplierDocuments { get; }
    DbSet<SupplierProduct> SupplierProducts { get; }
    DbSet<SupplierPriceHistoryEntry> SupplierPriceHistory { get; }

    DbSet<RequestType> RequestTypes { get; }
    DbSet<RequestTypeVersion> RequestTypeVersions { get; }
    DbSet<CustomFieldDefinition> CustomFieldDefinitions { get; }
    DbSet<WorkflowDefinition> WorkflowDefinitions { get; }
    DbSet<WorkflowVersion> WorkflowVersions { get; }
    DbSet<WorkflowStage> WorkflowStages { get; }
    DbSet<StageApproverRule> StageApproverRules { get; }
    DbSet<StageCondition> StageConditions { get; }
    DbSet<DocumentTemplate> DocumentTemplates { get; }
    DbSet<DocumentSequence> DocumentSequences { get; }

    DbSet<Request> Requests { get; }
    DbSet<RequestLine> RequestLines { get; }
    DbSet<ApprovalInstance> ApprovalInstances { get; }
    DbSet<ApprovalStageInstance> ApprovalStageInstances { get; }
    DbSet<ApprovalTask> ApprovalTasks { get; }
    DbSet<ApprovalAction> ApprovalActions { get; }
    DbSet<PurchaseOrder> PurchaseOrders { get; }
    DbSet<PurchaseOrderLine> PurchaseOrderLines { get; }
    DbSet<PurchaseOrderRevision> PurchaseOrderRevisions { get; }

    DbSet<InventoryBalance> InventoryBalances { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    DbSet<StockTransfer> StockTransfers { get; }
    DbSet<StockTransferLine> StockTransferLines { get; }
    DbSet<StockAdjustment> StockAdjustments { get; }
    DbSet<StockAdjustmentLine> StockAdjustmentLines { get; }
    DbSet<StockCount> StockCounts { get; }
    DbSet<StockCountLine> StockCountLines { get; }
    DbSet<StockReservation> StockReservations { get; }
    DbSet<GoodsReceipt> GoodsReceipts { get; }
    DbSet<GoodsReceiptLine> GoodsReceiptLines { get; }
    DbSet<ReorderSuggestion> ReorderSuggestions { get; }

    DbSet<Attachment> Attachments { get; }
    DbSet<ExchangeRate> ExchangeRates { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationRule> NotificationRules { get; }
    DbSet<NotificationTemplate> NotificationTemplates { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<BusinessEvent> BusinessEvents { get; }
    DbSet<DocumentSnapshot> DocumentSnapshots { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
