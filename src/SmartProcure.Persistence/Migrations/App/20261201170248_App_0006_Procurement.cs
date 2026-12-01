using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SmartProcure.Persistence.Security;

#nullable disable

namespace SmartProcure.Persistence.Migrations.App
{
    /// <inheritdoc />
    public partial class App_0006_Procurement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            UpTables(migrationBuilder);
            migrationBuilder.ApplyTenantSecurity();
        }

        private static void UpTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "procurement");

            migrationBuilder.CreateTable(
                name: "ApprovalInstances",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectType = table.Column<byte>(type: "tinyint", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CurrentStageNo = table.Column<int>(type: "int", nullable: true),
                    Cycle = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalInstances", x => x.Id);
                    table.UniqueConstraint("AK_ApprovalInstances_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ApprovalInstances_Completed", "([Status] = 1 AND [CompletedAt] IS NULL) OR ([Status] <> 1 AND [CompletedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ApprovalInstances_Cycle", "[Cycle] >= 1");
                    table.CheckConstraint("CK_ApprovalInstances_Status", "[Status] IN (1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_ApprovalInstances_SubjectType", "[SubjectType] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_ApprovalInstances_WorkflowVersions_WorkflowVersionId",
                        column: x => x.WorkflowVersionId,
                        principalSchema: "process",
                        principalTable: "WorkflowVersions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrders",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: true),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeliverToWarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    RevisionNo = table.Column<int>(type: "int", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(19,8)", precision: 19, scale: 8, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    DiscountTotal = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TaxTotal = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    TotalBase = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    PaymentTermId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExpectedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IssuedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CustomFields = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrders", x => x.Id);
                    table.UniqueConstraint("AK_PurchaseOrders_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_PurchaseOrders_CustomFields_IsJson", "[CustomFields] IS NULL OR ISJSON([CustomFields]) = 1");
                    table.CheckConstraint("CK_PurchaseOrders_ExchangeRate", "[ExchangeRate] > 0");
                    table.CheckConstraint("CK_PurchaseOrders_Number", "[Status] IN (1, 2, 8) OR [Number] IS NOT NULL");
                    table.CheckConstraint("CK_PurchaseOrders_RevisionNo", "[RevisionNo] >= 0");
                    table.CheckConstraint("CK_PurchaseOrders_Status", "[Status] IN (1, 2, 3, 4, 5, 6, 7, 8)");
                    table.CheckConstraint("CK_PurchaseOrders_Totals", "[Total] = [Subtotal] - [DiscountTotal] + [TaxTotal]");
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "org",
                        principalTable: "Branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_PaymentTerms_PaymentTermId",
                        column: x => x.PaymentTermId,
                        principalSchema: "supplier",
                        principalTable: "PaymentTerms",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "supplier",
                        principalTable: "Suppliers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseOrders_Warehouses_DeliverToWarehouseId",
                        column: x => x.DeliverToWarehouseId,
                        principalSchema: "org",
                        principalTable: "Warehouses",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Requests",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: true),
                    RequestTypeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CostCenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Priority = table.Column<byte>(type: "tinyint", nullable: false),
                    RequiredBy = table.Column<DateOnly>(type: "date", nullable: true),
                    Justification = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(19,8)", precision: 19, scale: 8, nullable: false),
                    EstimatedTotal = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    EstimatedTotalBase = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CustomFields = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Requests", x => x.Id);
                    table.UniqueConstraint("AK_Requests_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Requests_CustomFields_IsJson", "[CustomFields] IS NULL OR ISJSON([CustomFields]) = 1");
                    table.CheckConstraint("CK_Requests_ExchangeRate", "[ExchangeRate] > 0");
                    table.CheckConstraint("CK_Requests_Number", "[Status] IN (1, 10) OR [Number] IS NOT NULL");
                    table.CheckConstraint("CK_Requests_Priority", "[Priority] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Requests_Status", "[Status] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10)");
                    table.ForeignKey(
                        name: "FK_Requests_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "org",
                        principalTable: "Branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Requests_CostCenters_CostCenterId",
                        column: x => x.CostCenterId,
                        principalSchema: "org",
                        principalTable: "CostCenters",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Requests_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "org",
                        principalTable: "Departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Requests_OrganizationUsers_RequesterId",
                        column: x => x.RequesterId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Requests_RequestTypeVersions_RequestTypeVersionId",
                        column: x => x.RequestTypeVersionId,
                        principalSchema: "process",
                        principalTable: "RequestTypeVersions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovalStageInstances",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApprovalInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageNo = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ActivatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    DueAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalStageInstances", x => x.Id);
                    table.UniqueConstraint("AK_ApprovalStageInstances_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ApprovalStageInstances_StageNo", "[StageNo] >= 1");
                    table.CheckConstraint("CK_ApprovalStageInstances_Status", "[Status] IN (1, 2, 3, 4, 5)");
                    table.ForeignKey(
                        name: "FK_ApprovalStageInstances_ApprovalInstances_ApprovalInstanceId",
                        column: x => x.ApprovalInstanceId,
                        principalSchema: "procurement",
                        principalTable: "ApprovalInstances",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderRevisions",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionNo = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrderRevisions", x => x.Id);
                    table.UniqueConstraint("AK_PurchaseOrderRevisions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_PurchaseOrderRevisions_PurchaseOrders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalSchema: "procurement",
                        principalTable: "PurchaseOrders",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RequestLines",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineNo = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    EnteredUnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnteredQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EstimatedUnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    PreferredSupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FulfilledBaseQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CustomFields = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequestLines", x => x.Id);
                    table.UniqueConstraint("AK_RequestLines_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_RequestLines_CustomFields_IsJson", "[CustomFields] IS NULL OR ISJSON([CustomFields]) = 1");
                    table.CheckConstraint("CK_RequestLines_EnteredQty", "[EnteredQty] > 0");
                    table.CheckConstraint("CK_RequestLines_EstimatedUnitPrice", "[EstimatedUnitPrice] IS NULL OR [EstimatedUnitPrice] >= 0");
                    table.CheckConstraint("CK_RequestLines_FulfilledBaseQty", "[FulfilledBaseQty] BETWEEN 0 AND [BaseQty]");
                    table.CheckConstraint("CK_RequestLines_LineNo", "[LineNo] >= 1");
                    table.ForeignKey(
                        name: "FK_RequestLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "catalog",
                        principalTable: "Products",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RequestLines_Requests_RequestId",
                        column: x => x.RequestId,
                        principalSchema: "procurement",
                        principalTable: "Requests",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RequestLines_Suppliers_PreferredSupplierId",
                        column: x => x.PreferredSupplierId,
                        principalSchema: "supplier",
                        principalTable: "Suppliers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RequestLines_UnitsOfMeasure_EnteredUnitId",
                        column: x => x.EnteredUnitId,
                        principalSchema: "catalog",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovalActions",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OnBehalfOfUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<byte>(type: "tinyint", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ActedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalActions", x => x.Id);
                    table.UniqueConstraint("AK_ApprovalActions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ApprovalActions_Action", "[Action] IN (1, 2, 3, 4, 5, 6)");
                    table.CheckConstraint("CK_ApprovalActions_Comment", "[Action] NOT IN (2, 3) OR [Comment] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ApprovalActions_ApprovalStageInstances_StageInstanceId",
                        column: x => x.StageInstanceId,
                        principalSchema: "procurement",
                        principalTable: "ApprovalStageInstances",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalActions_OrganizationUsers_ActorUserId",
                        column: x => x.ActorUserId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalActions_OrganizationUsers_OnBehalfOfUserId",
                        column: x => x.OnBehalfOfUserId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovalTasks",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageInstanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssigneeUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OnBehalfOfUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalTasks", x => x.Id);
                    table.UniqueConstraint("AK_ApprovalTasks_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ApprovalTasks_Status", "[Status] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_ApprovalTasks_ApprovalStageInstances_StageInstanceId",
                        column: x => x.StageInstanceId,
                        principalSchema: "procurement",
                        principalTable: "ApprovalStageInstances",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalTasks_OrganizationUsers_AssigneeUserId",
                        column: x => x.AssigneeUserId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalTasks_OrganizationUsers_OnBehalfOfUserId",
                        column: x => x.OnBehalfOfUserId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderLines",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineNo = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PurchaseUnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderedQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    FactorToBase = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    OrderedBaseQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    TaxPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    ReceivedBaseQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CancelledBaseQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrderLines", x => x.Id);
                    table.UniqueConstraint("AK_PurchaseOrderLines_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_PurchaseOrderLines_LineNo", "[LineNo] >= 1");
                    table.CheckConstraint("CK_PurchaseOrderLines_OrderedQty", "[OrderedQty] > 0 AND [FactorToBase] > 0");
                    table.CheckConstraint("CK_PurchaseOrderLines_Percents", "[DiscountPercent] BETWEEN 0 AND 100 AND [TaxPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_PurchaseOrderLines_Progress", "[ReceivedBaseQty] >= 0 AND [CancelledBaseQty] >= 0 AND [ReceivedBaseQty] + [CancelledBaseQty] <= [OrderedBaseQty]");
                    table.CheckConstraint("CK_PurchaseOrderLines_UnitPrice", "[UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_PurchaseOrderLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "catalog",
                        principalTable: "Products",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseOrderLines_PurchaseOrders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalSchema: "procurement",
                        principalTable: "PurchaseOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseOrderLines_RequestLines_RequestLineId",
                        column: x => x.RequestLineId,
                        principalSchema: "procurement",
                        principalTable: "RequestLines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseOrderLines_UnitsOfMeasure_PurchaseUnitId",
                        column: x => x.PurchaseUnitId,
                        principalSchema: "catalog",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalActions_ActorUserId",
                schema: "procurement",
                table: "ApprovalActions",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalActions_OnBehalfOfUserId",
                schema: "procurement",
                table: "ApprovalActions",
                column: "OnBehalfOfUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalActions_StageInstanceId",
                schema: "procurement",
                table: "ApprovalActions",
                column: "StageInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalActions_TenantId_StageInstanceId",
                schema: "procurement",
                table: "ApprovalActions",
                columns: new[] { "TenantId", "StageInstanceId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalInstances_WorkflowVersionId",
                schema: "procurement",
                table: "ApprovalInstances",
                column: "WorkflowVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalInstances_TenantId_Subject_Cycle",
                schema: "procurement",
                table: "ApprovalInstances",
                columns: new[] { "TenantId", "SubjectType", "SubjectId", "Cycle" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalInstances_TenantId_Subject_Running",
                schema: "procurement",
                table: "ApprovalInstances",
                columns: new[] { "TenantId", "SubjectType", "SubjectId" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalStageInstances_ApprovalInstanceId",
                schema: "procurement",
                table: "ApprovalStageInstances",
                column: "ApprovalInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalStageInstances_TenantId_Status_DueAt",
                schema: "procurement",
                table: "ApprovalStageInstances",
                columns: new[] { "TenantId", "Status", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalStageInstances_TenantId_ApprovalInstanceId_StageNo",
                schema: "procurement",
                table: "ApprovalStageInstances",
                columns: new[] { "TenantId", "ApprovalInstanceId", "StageNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTasks_AssigneeUserId",
                schema: "procurement",
                table: "ApprovalTasks",
                column: "AssigneeUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTasks_OnBehalfOfUserId",
                schema: "procurement",
                table: "ApprovalTasks",
                column: "OnBehalfOfUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTasks_StageInstanceId",
                schema: "procurement",
                table: "ApprovalTasks",
                column: "StageInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalTasks_TenantId_AssigneeUserId_Status",
                schema: "procurement",
                table: "ApprovalTasks",
                columns: new[] { "TenantId", "AssigneeUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderLines_ProductId",
                schema: "procurement",
                table: "PurchaseOrderLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderLines_PurchaseOrderId",
                schema: "procurement",
                table: "PurchaseOrderLines",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderLines_PurchaseUnitId",
                schema: "procurement",
                table: "PurchaseOrderLines",
                column: "PurchaseUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderLines_RequestLineId",
                schema: "procurement",
                table: "PurchaseOrderLines",
                column: "RequestLineId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderLines_TenantId_RequestLineId",
                schema: "procurement",
                table: "PurchaseOrderLines",
                columns: new[] { "TenantId", "RequestLineId" });

            migrationBuilder.CreateIndex(
                name: "UX_PurchaseOrderLines_TenantId_PurchaseOrderId_LineNo",
                schema: "procurement",
                table: "PurchaseOrderLines",
                columns: new[] { "TenantId", "PurchaseOrderId", "LineNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderRevisions_PurchaseOrderId",
                schema: "procurement",
                table: "PurchaseOrderRevisions",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "UX_PurchaseOrderRevisions_TenantId_PurchaseOrderId_RevisionNo",
                schema: "procurement",
                table: "PurchaseOrderRevisions",
                columns: new[] { "TenantId", "PurchaseOrderId", "RevisionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_BranchId",
                schema: "procurement",
                table: "PurchaseOrders",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_DeliverToWarehouseId",
                schema: "procurement",
                table: "PurchaseOrders",
                column: "DeliverToWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_PaymentTermId",
                schema: "procurement",
                table: "PurchaseOrders",
                column: "PaymentTermId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_SupplierId",
                schema: "procurement",
                table: "PurchaseOrders",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_TenantId_Status_ExpectedDate",
                schema: "procurement",
                table: "PurchaseOrders",
                columns: new[] { "TenantId", "Status", "ExpectedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_TenantId_SupplierId_Status",
                schema: "procurement",
                table: "PurchaseOrders",
                columns: new[] { "TenantId", "SupplierId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_PurchaseOrders_TenantId_Number",
                schema: "procurement",
                table: "PurchaseOrders",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "[Number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RequestLines_EnteredUnitId",
                schema: "procurement",
                table: "RequestLines",
                column: "EnteredUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestLines_PreferredSupplierId",
                schema: "procurement",
                table: "RequestLines",
                column: "PreferredSupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestLines_ProductId",
                schema: "procurement",
                table: "RequestLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestLines_RequestId",
                schema: "procurement",
                table: "RequestLines",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestLines_TenantId_ProductId",
                schema: "procurement",
                table: "RequestLines",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "UX_RequestLines_TenantId_RequestId_LineNo",
                schema: "procurement",
                table: "RequestLines",
                columns: new[] { "TenantId", "RequestId", "LineNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_BranchId",
                schema: "procurement",
                table: "Requests",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_CostCenterId",
                schema: "procurement",
                table: "Requests",
                column: "CostCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_DepartmentId",
                schema: "procurement",
                table: "Requests",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_RequesterId",
                schema: "procurement",
                table: "Requests",
                column: "RequesterId");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_RequestTypeVersionId",
                schema: "procurement",
                table: "Requests",
                column: "RequestTypeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_TenantId_RequesterId_Status",
                schema: "procurement",
                table: "Requests",
                columns: new[] { "TenantId", "RequesterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Requests_TenantId_Status_BranchId",
                schema: "procurement",
                table: "Requests",
                columns: new[] { "TenantId", "Status", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "UX_Requests_TenantId_Number",
                schema: "procurement",
                table: "Requests",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "[Number] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'[security].[TenantIsolation]') IS NOT NULL DROP SECURITY POLICY [security].[TenantIsolation];");
            DownTables(migrationBuilder);
        }

        private static void DownTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApprovalActions",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "ApprovalTasks",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "PurchaseOrderLines",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "PurchaseOrderRevisions",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "ApprovalStageInstances",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "RequestLines",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "PurchaseOrders",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "ApprovalInstances",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "Requests",
                schema: "procurement");
        }
    }
}
