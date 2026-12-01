using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SmartProcure.Persistence.Security;

#nullable disable

namespace SmartProcure.Persistence.Migrations.App
{
    /// <inheritdoc />
    public partial class App_0005_Process : Migration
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
                name: "process");

            migrationBuilder.CreateTable(
                name: "CustomFieldDefinitions",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerType = table.Column<byte>(type: "tinyint", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Level = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DataType = table.Column<byte>(type: "tinyint", nullable: false),
                    Options = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    Validation = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsFilterable = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldDefinitions", x => x.Id);
                    table.UniqueConstraint("AK_CustomFieldDefinitions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_CustomFieldDefinitions_DataType", "[DataType] IN (1, 2, 3, 4, 5, 6, 7)");
                    table.CheckConstraint("CK_CustomFieldDefinitions_Label_IsJson", "[Label] IS NULL OR ISJSON([Label]) = 1");
                    table.CheckConstraint("CK_CustomFieldDefinitions_Level", "[Level] IN (1, 2)");
                    table.CheckConstraint("CK_CustomFieldDefinitions_Options_IsJson", "[Options] IS NULL OR ISJSON([Options]) = 1");
                    table.CheckConstraint("CK_CustomFieldDefinitions_Owner", "[OwnerType] <> 1 OR [OwnerId] IS NOT NULL");
                    table.CheckConstraint("CK_CustomFieldDefinitions_OwnerType", "[OwnerType] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_CustomFieldDefinitions_Validation_IsJson", "[Validation] IS NULL OR ISJSON([Validation]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "DocumentSequences",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SequenceKey = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Prefix = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Pattern = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    ResetPolicy = table.Column<byte>(type: "tinyint", nullable: false),
                    CurrentPeriod = table.Column<int>(type: "int", nullable: false),
                    NextValue = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentSequences", x => x.Id);
                    table.UniqueConstraint("AK_DocumentSequences_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_DocumentSequences_NextValue", "[NextValue] >= 1");
                    table.CheckConstraint("CK_DocumentSequences_Period", "([ResetPolicy] = 1 AND [CurrentPeriod] = 0) OR ([ResetPolicy] = 2 AND [CurrentPeriod] >= 2000)");
                    table.CheckConstraint("CK_DocumentSequences_ResetPolicy", "[ResetPolicy] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_DocumentSequences_Branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "org",
                        principalTable: "Branches",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DocumentTemplates",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentType = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Language = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentTemplates", x => x.Id);
                    table.UniqueConstraint("AK_DocumentTemplates_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_DocumentTemplates_DocumentType", "[DocumentType] IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "WorkflowDefinitions",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AppliesTo = table.Column<byte>(type: "tinyint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowDefinitions", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowDefinitions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_WorkflowDefinitions_AppliesTo", "[AppliesTo] IN (1, 2)");
                    table.CheckConstraint("CK_WorkflowDefinitions_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "WorkflowVersions",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ReturnBehavior = table.Column<byte>(type: "tinyint", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowVersions", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowVersions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_WorkflowVersions_PublishedAt", "[Status] = 1 OR [PublishedAt] IS NOT NULL");
                    table.CheckConstraint("CK_WorkflowVersions_ReturnBehavior", "[ReturnBehavior] IN (1, 2)");
                    table.CheckConstraint("CK_WorkflowVersions_Status", "[Status] IN (1, 2, 3)");
                    table.CheckConstraint("CK_WorkflowVersions_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_WorkflowVersions_WorkflowDefinitions_WorkflowDefinitionId",
                        column: x => x.WorkflowDefinitionId,
                        principalSchema: "process",
                        principalTable: "WorkflowDefinitions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "WorkflowStages",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkflowVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageNo = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Mode = table.Column<byte>(type: "tinyint", nullable: false),
                    RequiredApprovals = table.Column<int>(type: "int", nullable: true),
                    SlaHours = table.Column<int>(type: "int", nullable: true),
                    EscalateToRule = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowStages", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowStages_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_WorkflowStages_EscalateToRule_IsJson", "[EscalateToRule] IS NULL OR ISJSON([EscalateToRule]) = 1");
                    table.CheckConstraint("CK_WorkflowStages_Mode", "[Mode] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_WorkflowStages_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                    table.CheckConstraint("CK_WorkflowStages_RequiredApprovals", "([Mode] = 4 AND [RequiredApprovals] >= 1) OR ([Mode] <> 4 AND [RequiredApprovals] IS NULL)");
                    table.CheckConstraint("CK_WorkflowStages_SlaHours", "[SlaHours] IS NULL OR [SlaHours] >= 1");
                    table.CheckConstraint("CK_WorkflowStages_StageNo", "[StageNo] >= 1");
                    table.ForeignKey(
                        name: "FK_WorkflowStages_WorkflowVersions_WorkflowVersionId",
                        column: x => x.WorkflowVersionId,
                        principalSchema: "process",
                        principalTable: "WorkflowVersions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StageApproverRules",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RuleType = table.Column<byte>(type: "tinyint", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StageApproverRules", x => x.Id);
                    table.UniqueConstraint("AK_StageApproverRules_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StageApproverRules_RuleType", "[RuleType] IN (1, 2, 3, 4, 5, 6)");
                    table.CheckConstraint("CK_StageApproverRules_Target", "([RuleType] = 1 AND [UserId] IS NOT NULL AND [RoleId] IS NULL) OR ([RuleType] IN (2, 3, 4) AND [RoleId] IS NOT NULL AND [UserId] IS NULL) OR ([RuleType] IN (5, 6) AND [UserId] IS NULL AND [RoleId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_StageApproverRules_OrganizationUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StageApproverRules_Roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "org",
                        principalTable: "Roles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StageApproverRules_WorkflowStages_StageId",
                        column: x => x.StageId,
                        principalSchema: "process",
                        principalTable: "WorkflowStages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StageConditions",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Expression = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StageConditions", x => x.Id);
                    table.UniqueConstraint("AK_StageConditions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_StageConditions_Expression_IsJson", "[Expression] IS NULL OR ISJSON([Expression]) = 1");
                    table.ForeignKey(
                        name: "FK_StageConditions_WorkflowStages_StageId",
                        column: x => x.StageId,
                        principalSchema: "process",
                        principalTable: "WorkflowStages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RequestTypes",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IconKey = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CurrentVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequestTypes", x => x.Id);
                    table.UniqueConstraint("AK_RequestTypes_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_RequestTypes_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "RequestTypeVersions",
                schema: "process",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Behavior = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WorkflowVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NumberingSequenceKey = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequestTypeVersions", x => x.Id);
                    table.UniqueConstraint("AK_RequestTypeVersions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_RequestTypeVersions_Behavior_IsJson", "[Behavior] IS NULL OR ISJSON([Behavior]) = 1");
                    table.CheckConstraint("CK_RequestTypeVersions_PublishedAt", "[Status] = 1 OR [PublishedAt] IS NOT NULL");
                    table.CheckConstraint("CK_RequestTypeVersions_Status", "[Status] IN (1, 2, 3)");
                    table.CheckConstraint("CK_RequestTypeVersions_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_RequestTypeVersions_DocumentTemplates_DocumentTemplateId",
                        column: x => x.DocumentTemplateId,
                        principalSchema: "process",
                        principalTable: "DocumentTemplates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RequestTypeVersions_RequestTypes_RequestTypeId",
                        column: x => x.RequestTypeId,
                        principalSchema: "process",
                        principalTable: "RequestTypes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RequestTypeVersions_WorkflowVersions_WorkflowVersionId",
                        column: x => x.WorkflowVersionId,
                        principalSchema: "process",
                        principalTable: "WorkflowVersions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "UX_CustomFieldDefinitions_Owner_Level_Code",
                schema: "process",
                table: "CustomFieldDefinitions",
                columns: new[] { "TenantId", "OwnerType", "OwnerId", "Level", "Code" },
                unique: true,
                filter: "[OwnerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSequences_BranchId",
                schema: "process",
                table: "DocumentSequences",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "UX_DocumentSequences_TenantId_Key_Branch_Period",
                schema: "process",
                table: "DocumentSequences",
                columns: new[] { "TenantId", "SequenceKey", "BranchId", "CurrentPeriod" },
                unique: true,
                filter: "[BranchId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_DocumentTemplates_TenantId_DocumentType_Code_Language",
                schema: "process",
                table: "DocumentTemplates",
                columns: new[] { "TenantId", "DocumentType", "Code", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RequestTypes_CurrentVersionId",
                schema: "process",
                table: "RequestTypes",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_RequestTypes_TenantId_Code",
                schema: "process",
                table: "RequestTypes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RequestTypeVersions_DocumentTemplateId",
                schema: "process",
                table: "RequestTypeVersions",
                column: "DocumentTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestTypeVersions_RequestTypeId",
                schema: "process",
                table: "RequestTypeVersions",
                column: "RequestTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_RequestTypeVersions_WorkflowVersionId",
                schema: "process",
                table: "RequestTypeVersions",
                column: "WorkflowVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_RequestTypeVersions_TenantId_RequestTypeId_VersionNo",
                schema: "process",
                table: "RequestTypeVersions",
                columns: new[] { "TenantId", "RequestTypeId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StageApproverRules_RoleId",
                schema: "process",
                table: "StageApproverRules",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_StageApproverRules_StageId",
                schema: "process",
                table: "StageApproverRules",
                column: "StageId");

            migrationBuilder.CreateIndex(
                name: "IX_StageApproverRules_TenantId_StageId",
                schema: "process",
                table: "StageApproverRules",
                columns: new[] { "TenantId", "StageId" });

            migrationBuilder.CreateIndex(
                name: "IX_StageApproverRules_UserId",
                schema: "process",
                table: "StageApproverRules",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StageConditions_StageId",
                schema: "process",
                table: "StageConditions",
                column: "StageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_StageConditions_TenantId_StageId",
                schema: "process",
                table: "StageConditions",
                columns: new[] { "TenantId", "StageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_WorkflowDefinitions_TenantId_Code",
                schema: "process",
                table: "WorkflowDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStages_WorkflowVersionId",
                schema: "process",
                table: "WorkflowStages",
                column: "WorkflowVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_WorkflowStages_TenantId_WorkflowVersionId_StageNo",
                schema: "process",
                table: "WorkflowStages",
                columns: new[] { "TenantId", "WorkflowVersionId", "StageNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowVersions_WorkflowDefinitionId",
                schema: "process",
                table: "WorkflowVersions",
                column: "WorkflowDefinitionId");

            migrationBuilder.CreateIndex(
                name: "UX_WorkflowVersions_TenantId_WorkflowDefinitionId_VersionNo",
                schema: "process",
                table: "WorkflowVersions",
                columns: new[] { "TenantId", "WorkflowDefinitionId", "VersionNo" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RequestTypes_RequestTypeVersions_CurrentVersionId",
                schema: "process",
                table: "RequestTypes",
                column: "CurrentVersionId",
                principalSchema: "process",
                principalTable: "RequestTypeVersions",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'[security].[TenantIsolation]') IS NOT NULL DROP SECURITY POLICY [security].[TenantIsolation];");
            DownTables(migrationBuilder);
        }

        private static void DownTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RequestTypes_RequestTypeVersions_CurrentVersionId",
                schema: "process",
                table: "RequestTypes");

            migrationBuilder.DropTable(
                name: "CustomFieldDefinitions",
                schema: "process");

            migrationBuilder.DropTable(
                name: "DocumentSequences",
                schema: "process");

            migrationBuilder.DropTable(
                name: "StageApproverRules",
                schema: "process");

            migrationBuilder.DropTable(
                name: "StageConditions",
                schema: "process");

            migrationBuilder.DropTable(
                name: "WorkflowStages",
                schema: "process");

            migrationBuilder.DropTable(
                name: "RequestTypeVersions",
                schema: "process");

            migrationBuilder.DropTable(
                name: "DocumentTemplates",
                schema: "process");

            migrationBuilder.DropTable(
                name: "RequestTypes",
                schema: "process");

            migrationBuilder.DropTable(
                name: "WorkflowVersions",
                schema: "process");

            migrationBuilder.DropTable(
                name: "WorkflowDefinitions",
                schema: "process");
        }
    }
}
