using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;
using SmartProcure.Domain.Processes;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Suppliers;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

// Phase 2 spec, section 4.6 (procurement schema).
// Money decimal(19,4), exchange rates decimal(19,8), quantities decimal(18,4), factors decimal(18,6), percents decimal(9,4).

internal sealed class RequestConfig : IEntityTypeConfiguration<Request>
{
    public void Configure(EntityTypeBuilder<Request> b)
    {
        b.ToTable("Requests", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Number).HasMaxLength(40).IsUnicode(false);
        b.Property(x => x.Justification).HasMaxLength(2000);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.ExchangeRate).HasPrecision(19, 8);
        b.Property(x => x.EstimatedTotal).HasPrecision(19, 4);
        b.Property(x => x.EstimatedTotalBase).HasPrecision(19, 4);
        b.Property(x => x.CustomFieldsJson).HasColumnName("CustomFields").IsJson();

        // Drafts have no number yet (numbers are assigned on submit), so uniqueness covers numbered rows only.
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter("[Number] IS NOT NULL")
            .HasDatabaseName("UX_Requests_TenantId_Number");
        b.HasIndex(x => new { x.TenantId, x.Status, x.BranchId }).HasDatabaseName("IX_Requests_TenantId_Status_BranchId");
        b.HasIndex(x => new { x.TenantId, x.RequesterId, x.Status }).HasDatabaseName("IX_Requests_TenantId_RequesterId_Status");

        b.HasOne<RequestTypeVersion>().WithMany().HasForeignKey(x => x.RequestTypeVersionId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.NoAction);

        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.RequestId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasEnumCheck<Request, RequestStatus>("Requests", nameof(Request.Status));
        b.HasEnumCheck<Request, RequestPriority>("Requests", nameof(Request.Priority));
        b.HasJsonCheck("Requests", "CustomFields");
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Requests_ExchangeRate", "[ExchangeRate] > 0");
            // Drafts (1) and drafts cancelled before submit (10) may have no number.
            t.HasCheckConstraint("CK_Requests_Number", "[Status] IN (1, 10) OR [Number] IS NOT NULL");
        });
    }
}

internal sealed class RequestLineConfig : IEntityTypeConfiguration<RequestLine>
{
    public void Configure(EntityTypeBuilder<RequestLine> b)
    {
        b.ToTable("RequestLines", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.EnteredQty).HasPrecision(18, 4);
        b.Property(x => x.BaseQty).HasPrecision(18, 4);
        b.Property(x => x.FulfilledBaseQty).HasPrecision(18, 4);
        b.Property(x => x.EstimatedUnitPrice).HasPrecision(19, 4);
        b.Property(x => x.CustomFieldsJson).HasColumnName("CustomFields").IsJson();

        b.HasIndex(x => new { x.TenantId, x.RequestId, x.LineNo }).IsUnique().HasDatabaseName("UX_RequestLines_TenantId_RequestId_LineNo");
        b.HasIndex(x => new { x.TenantId, x.ProductId }).HasDatabaseName("IX_RequestLines_TenantId_ProductId");

        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.EnteredUnitId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Supplier>().WithMany().HasForeignKey(x => x.PreferredSupplierId).OnDelete(DeleteBehavior.NoAction);

        b.HasJsonCheck("RequestLines", "CustomFields");
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_RequestLines_LineNo", "[LineNo] >= 1");
            t.HasCheckConstraint("CK_RequestLines_EnteredQty", "[EnteredQty] > 0");
            t.HasCheckConstraint("CK_RequestLines_FulfilledBaseQty", "[FulfilledBaseQty] BETWEEN 0 AND [BaseQty]");
            t.HasCheckConstraint("CK_RequestLines_EstimatedUnitPrice", "[EstimatedUnitPrice] IS NULL OR [EstimatedUnitPrice] >= 0");
        });
    }
}

internal sealed class ApprovalInstanceConfig : IEntityTypeConfiguration<ApprovalInstance>
{
    public void Configure(EntityTypeBuilder<ApprovalInstance> b)
    {
        b.ToTable("ApprovalInstances", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();

        // SubjectId is polymorphic (request or purchase order), so it has no FK. At most one running approval per subject.
        b.HasIndex(x => new { x.TenantId, x.SubjectType, x.SubjectId }).IsUnique().HasFilter("[Status] = 1")
            .HasDatabaseName("UX_ApprovalInstances_TenantId_Subject_Running");
        b.HasIndex(x => new { x.TenantId, x.SubjectType, x.SubjectId, x.Cycle }).IsUnique()
            .HasDatabaseName("UX_ApprovalInstances_TenantId_Subject_Cycle");

        b.HasOne<WorkflowVersion>().WithMany().HasForeignKey(x => x.WorkflowVersionId).OnDelete(DeleteBehavior.NoAction);
        b.HasMany(x => x.Stages).WithOne().HasForeignKey(s => s.ApprovalInstanceId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Stages).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasEnumCheck<ApprovalInstance, ApprovalSubjectType>("ApprovalInstances", nameof(ApprovalInstance.SubjectType));
        b.HasEnumCheck<ApprovalInstance, ApprovalInstanceStatus>("ApprovalInstances", nameof(ApprovalInstance.Status));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ApprovalInstances_Cycle", "[Cycle] >= 1");
            t.HasCheckConstraint("CK_ApprovalInstances_Completed", "([Status] = 1 AND [CompletedAt] IS NULL) OR ([Status] <> 1 AND [CompletedAt] IS NOT NULL)");
        });
    }
}

internal sealed class ApprovalStageInstanceConfig : IEntityTypeConfiguration<ApprovalStageInstance>
{
    public void Configure(EntityTypeBuilder<ApprovalStageInstance> b)
    {
        b.ToTable("ApprovalStageInstances", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.TenantId, x.ApprovalInstanceId, x.StageNo }).IsUnique()
            .HasDatabaseName("UX_ApprovalStageInstances_TenantId_ApprovalInstanceId_StageNo");
        // The escalation job scans active stages past their SLA.
        b.HasIndex(x => new { x.TenantId, x.Status, x.DueAt }).HasDatabaseName("IX_ApprovalStageInstances_TenantId_Status_DueAt");

        b.HasMany(x => x.Tasks).WithOne().HasForeignKey(t => t.StageInstanceId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Tasks).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(x => x.Actions).WithOne().HasForeignKey(a => a.StageInstanceId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Actions).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasEnumCheck<ApprovalStageInstance, StageInstanceStatus>("ApprovalStageInstances", nameof(ApprovalStageInstance.Status));
        b.ToTable(t => t.HasCheckConstraint("CK_ApprovalStageInstances_StageNo", "[StageNo] >= 1"));
    }
}

internal sealed class ApprovalTaskConfig : IEntityTypeConfiguration<ApprovalTask>
{
    public void Configure(EntityTypeBuilder<ApprovalTask> b)
    {
        b.ToTable("ApprovalTasks", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        // "My approvals" inbox.
        b.HasIndex(x => new { x.TenantId, x.AssigneeUserId, x.Status }).HasDatabaseName("IX_ApprovalTasks_TenantId_AssigneeUserId_Status");
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.AssigneeUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.OnBehalfOfUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<ApprovalTask, ApprovalTaskStatus>("ApprovalTasks", nameof(ApprovalTask.Status));
    }
}

internal sealed class ApprovalActionConfig : IEntityTypeConfiguration<ApprovalAction>
{
    public void Configure(EntityTypeBuilder<ApprovalAction> b)
    {
        b.ToTable("ApprovalActions", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Comment).HasMaxLength(2000);
        b.HasIndex(x => new { x.TenantId, x.StageInstanceId }).HasDatabaseName("IX_ApprovalActions_TenantId_StageInstanceId");
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<OrganizationUser>().WithMany().HasForeignKey(x => x.OnBehalfOfUserId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<ApprovalAction, ApprovalActionType>("ApprovalActions", nameof(ApprovalAction.Action));
        b.ToTable(t => t.HasCheckConstraint("CK_ApprovalActions_Comment", "[Action] NOT IN (2, 3) OR [Comment] IS NOT NULL"));
    }
}

internal sealed class PurchaseOrderConfig : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        b.ToTable("PurchaseOrders", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Number).HasMaxLength(40).IsUnicode(false);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.ExchangeRate).HasPrecision(19, 8);
        foreach (var money in new[] { nameof(PurchaseOrder.Subtotal), nameof(PurchaseOrder.DiscountTotal), nameof(PurchaseOrder.TaxTotal), nameof(PurchaseOrder.Total), nameof(PurchaseOrder.TotalBase) })
        {
            b.Property<decimal>(money).HasPrecision(19, 4);
        }
        b.Property(x => x.CustomFieldsJson).HasColumnName("CustomFields").IsJson();

        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter("[Number] IS NOT NULL")
            .HasDatabaseName("UX_PurchaseOrders_TenantId_Number");
        b.HasIndex(x => new { x.TenantId, x.SupplierId, x.Status }).HasDatabaseName("IX_PurchaseOrders_TenantId_SupplierId_Status");
        b.HasIndex(x => new { x.TenantId, x.Status, x.ExpectedDate }).HasDatabaseName("IX_PurchaseOrders_TenantId_Status_ExpectedDate");

        b.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.DeliverToWarehouseId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<PaymentTerm>().WithMany().HasForeignKey(x => x.PaymentTermId).OnDelete(DeleteBehavior.NoAction);

        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.PurchaseOrderId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(x => x.Revisions).WithOne().HasForeignKey(r => r.PurchaseOrderId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasEnumCheck<PurchaseOrder, PurchaseOrderStatus>("PurchaseOrders", nameof(PurchaseOrder.Status));
        b.HasJsonCheck("PurchaseOrders", "CustomFields");
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PurchaseOrders_ExchangeRate", "[ExchangeRate] > 0");
            t.HasCheckConstraint("CK_PurchaseOrders_RevisionNo", "[RevisionNo] >= 0");
            // Draft (1), pending approval (2) and cancelled-before-issue (8) may have no number.
            t.HasCheckConstraint("CK_PurchaseOrders_Number", "[Status] IN (1, 2, 8) OR [Number] IS NOT NULL");
            t.HasCheckConstraint("CK_PurchaseOrders_Totals", "[Total] = [Subtotal] - [DiscountTotal] + [TaxTotal]");
        });
    }
}

internal sealed class PurchaseOrderLineConfig : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> b)
    {
        b.ToTable("PurchaseOrderLines", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.OrderedQty).HasPrecision(18, 4);
        b.Property(x => x.FactorToBase).HasPrecision(18, 6);
        b.Property(x => x.OrderedBaseQty).HasPrecision(18, 4);
        b.Property(x => x.ReceivedBaseQty).HasPrecision(18, 4);
        b.Property(x => x.CancelledBaseQty).HasPrecision(18, 4);
        b.Property(x => x.UnitPrice).HasPrecision(19, 4);
        b.Property(x => x.LineTotal).HasPrecision(19, 4);
        b.Property(x => x.DiscountPercent).HasPrecision(9, 4);
        b.Property(x => x.TaxPercent).HasPrecision(9, 4);

        b.HasIndex(x => new { x.TenantId, x.PurchaseOrderId, x.LineNo }).IsUnique()
            .HasDatabaseName("UX_PurchaseOrderLines_TenantId_PurchaseOrderId_LineNo");
        b.HasIndex(x => new { x.TenantId, x.RequestLineId }).HasDatabaseName("IX_PurchaseOrderLines_TenantId_RequestLineId");

        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<RequestLine>().WithMany().HasForeignKey(x => x.RequestLineId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.PurchaseUnitId).OnDelete(DeleteBehavior.NoAction);

        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PurchaseOrderLines_LineNo", "[LineNo] >= 1");
            t.HasCheckConstraint("CK_PurchaseOrderLines_OrderedQty", "[OrderedQty] > 0 AND [FactorToBase] > 0");
            t.HasCheckConstraint("CK_PurchaseOrderLines_UnitPrice", "[UnitPrice] >= 0");
            t.HasCheckConstraint("CK_PurchaseOrderLines_Percents", "[DiscountPercent] BETWEEN 0 AND 100 AND [TaxPercent] BETWEEN 0 AND 100");
            t.HasCheckConstraint("CK_PurchaseOrderLines_Progress",
                "[ReceivedBaseQty] >= 0 AND [CancelledBaseQty] >= 0 AND [ReceivedBaseQty] + [CancelledBaseQty] <= [OrderedBaseQty]");
        });
    }
}

internal sealed class PurchaseOrderRevisionConfig : IEntityTypeConfiguration<PurchaseOrderRevision>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderRevision> b)
    {
        b.ToTable("PurchaseOrderRevisions", Schemas.Procurement);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Reason).HasMaxLength(500);
        // SnapshotId -> common.DocumentSnapshots: FK added with the common schema.
        b.HasIndex(x => new { x.TenantId, x.PurchaseOrderId, x.RevisionNo }).IsUnique()
            .HasDatabaseName("UX_PurchaseOrderRevisions_TenantId_PurchaseOrderId_RevisionNo");
    }
}
