using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SmartProcure.Persistence.Security;

#nullable disable

namespace SmartProcure.Persistence.Migrations.App
{
    /// <inheritdoc />
    public partial class App_0008_Common : Migration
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
                name: "common");

            migrationBuilder.CreateTable(
                name: "Attachments",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "varchar(127)", unicode: false, maxLength: 127, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    BlobPath = table.Column<string>(type: "varchar(400)", unicode: false, maxLength: 400, nullable: false),
                    ScanStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    UploadedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attachments", x => x.Id);
                    table.UniqueConstraint("AK_Attachments_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Attachments_BlobPath", "[BlobPath] LIKE 'tenants/' + CONVERT(varchar(36), [TenantId]) + '/%'");
                    table.CheckConstraint("CK_Attachments_ScanStatus", "[ScanStatus] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Attachments_Size", "[SizeBytes] > 0");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<byte>(type: "tinyint", nullable: false),
                    Changes = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OnBehalfOfUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CorrelationId = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.UniqueConstraint("AK_AuditLogs_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_AuditLogs_Action", "[Action] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_AuditLogs_Changes_IsJson", "[Changes] IS NULL OR ISJSON([Changes]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "BackgroundJobRuns",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    JobName = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ItemsProcessed = table.Column<int>(type: "int", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BackgroundJobRuns", x => x.Id);
                    table.CheckConstraint("CK_BackgroundJobRuns_Status", "[Status] IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "BusinessEvents",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    SubjectType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Data = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessEvents", x => x.Id);
                    table.UniqueConstraint("AK_BusinessEvents_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_BusinessEvents_Data_IsJson", "[Data] IS NULL OR ISJSON([Data]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "DocumentSnapshots",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    ContentHash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentSnapshots", x => x.Id);
                    table.UniqueConstraint("AK_DocumentSnapshots_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_DocumentSnapshots_Content_IsJson", "[Content] IS NULL OR ISJSON([Content]) = 1");
                    table.CheckConstraint("CK_DocumentSnapshots_Version", "[Version] >= 1");
                });

            migrationBuilder.CreateTable(
                name: "ExchangeRates",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromCurrency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ToCurrency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(19,8)", precision: 19, scale: 8, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExchangeRates", x => x.Id);
                    table.UniqueConstraint("AK_ExchangeRates_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_ExchangeRates_Currencies", "[FromCurrency] <> [ToCurrency]");
                    table.CheckConstraint("CK_ExchangeRates_Rate", "[Rate] > 0");
                    table.CheckConstraint("CK_ExchangeRates_Source", "[Source] IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    TitleKey = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    LinkUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReadAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.UniqueConstraint("AK_Notifications_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Notifications_Payload_IsJson", "[Payload] IS NULL OR ISJSON([Payload]) = 1");
                    table.ForeignKey(
                        name: "FK_Notifications_OrganizationUsers_RecipientUserId",
                        column: x => x.RecipientUserId,
                        principalSchema: "org",
                        principalTable: "OrganizationUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationTemplates",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: false),
                    Language = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationTemplates", x => x.Id);
                    table.UniqueConstraint("AK_NotificationTemplates_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_NotificationTemplates_Channel", "[Channel] IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                    table.CheckConstraint("CK_OutboxMessages_Attempts", "[Attempts] >= 0");
                    table.CheckConstraint("CK_OutboxMessages_Payload_IsJson", "[Payload] IS NULL OR ISJSON([Payload]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "NotificationRules",
                schema: "common",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: false),
                    RecipientRule = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationRules", x => x.Id);
                    table.UniqueConstraint("AK_NotificationRules_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_NotificationRules_Channel", "[Channel] IN (1, 2)");
                    table.CheckConstraint("CK_NotificationRules_RecipientRule_IsJson", "[RecipientRule] IS NULL OR ISJSON([RecipientRule]) = 1");
                    table.ForeignKey(
                        name: "FK_NotificationRules_NotificationTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "common",
                        principalTable: "NotificationTemplates",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_TenantId_Entity",
                schema: "common",
                table: "Attachments",
                columns: new[] { "TenantId", "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_TenantId_Entity_OccurredAt",
                schema: "common",
                table: "AuditLogs",
                columns: new[] { "TenantId", "EntityType", "EntityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobRuns_JobName_StartedAt",
                schema: "common",
                table: "BackgroundJobRuns",
                columns: new[] { "JobName", "StartedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessEvents_TenantId_Subject_OccurredAt",
                schema: "common",
                table: "BusinessEvents",
                columns: new[] { "TenantId", "SubjectType", "SubjectId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "UX_DocumentSnapshots_TenantId_Document_Version",
                schema: "common",
                table: "DocumentSnapshots",
                columns: new[] { "TenantId", "DocumentType", "DocumentId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ExchangeRates_TenantId_From_To_EffectiveDate",
                schema: "common",
                table: "ExchangeRates",
                columns: new[] { "TenantId", "FromCurrency", "ToCurrency", "EffectiveDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRules_TemplateId",
                schema: "common",
                table: "NotificationRules",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRules_TenantId_EventType",
                schema: "common",
                table: "NotificationRules",
                columns: new[] { "TenantId", "EventType" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientUserId",
                schema: "common",
                table: "Notifications",
                column: "RecipientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_TenantId_Recipient_ReadAt_CreatedAt",
                schema: "common",
                table: "Notifications",
                columns: new[] { "TenantId", "RecipientUserId", "ReadAt", "CreatedAt" },
                descending: new[] { false, false, false, true });

            migrationBuilder.CreateIndex(
                name: "UX_NotificationTemplates_TenantId_Code_Channel_Language",
                schema: "common",
                table: "NotificationTemplates",
                columns: new[] { "TenantId", "Code", "Channel", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Pending",
                schema: "common",
                table: "OutboxMessages",
                columns: new[] { "ProcessedAt", "NextAttemptAt" },
                filter: "[ProcessedAt] IS NULL");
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
                name: "Attachments",
                schema: "common");

            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "common");

            migrationBuilder.DropTable(
                name: "BackgroundJobRuns",
                schema: "common");

            migrationBuilder.DropTable(
                name: "BusinessEvents",
                schema: "common");

            migrationBuilder.DropTable(
                name: "DocumentSnapshots",
                schema: "common");

            migrationBuilder.DropTable(
                name: "ExchangeRates",
                schema: "common");

            migrationBuilder.DropTable(
                name: "NotificationRules",
                schema: "common");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "common");

            migrationBuilder.DropTable(
                name: "OutboxMessages",
                schema: "common");

            migrationBuilder.DropTable(
                name: "NotificationTemplates",
                schema: "common");
        }
    }
}
