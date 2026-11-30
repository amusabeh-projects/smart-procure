using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SmartProcure.Persistence.Security;

#nullable disable

namespace SmartProcure.Persistence.Migrations.App
{
    /// <inheritdoc />
    public partial class App_0004_Supplier : Migration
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
                name: "supplier");

            migrationBuilder.CreateTable(
                name: "PaymentTerms",
                schema: "supplier",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DueDays = table.Column<int>(type: "int", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    DiscountDays = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_PaymentTerms", x => x.Id);
                    table.UniqueConstraint("AK_PaymentTerms_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_PaymentTerms_Discount", "([DiscountPercent] IS NULL AND [DiscountDays] IS NULL) OR ([DiscountPercent] BETWEEN 0 AND 100 AND [DiscountDays] BETWEEN 0 AND [DueDays])");
                    table.CheckConstraint("CK_PaymentTerms_DueDays", "[DueDays] >= 0");
                    table.CheckConstraint("CK_PaymentTerms_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "Suppliers",
                schema: "supplier",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameTranslations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TaxNumber = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    PaymentTermId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplierAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CustomFields = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_Suppliers", x => x.Id);
                    table.UniqueConstraint("AK_Suppliers_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_Suppliers_CustomFields_IsJson", "[CustomFields] IS NULL OR ISJSON([CustomFields]) = 1");
                    table.CheckConstraint("CK_Suppliers_NameTranslations_IsJson", "[NameTranslations] IS NULL OR ISJSON([NameTranslations]) = 1");
                    table.CheckConstraint("CK_Suppliers_Status", "[Status] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_Suppliers_PaymentTerms_PaymentTermId",
                        column: x => x.PaymentTermId,
                        principalSchema: "supplier",
                        principalTable: "PaymentTerms",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupplierContacts",
                schema: "supplier",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierContacts", x => x.Id);
                    table.UniqueConstraint("AK_SupplierContacts_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_SupplierContacts_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "supplier",
                        principalTable: "Suppliers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupplierDocuments",
                schema: "supplier",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentType = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    AttachmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpiresAt = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierDocuments", x => x.Id);
                    table.UniqueConstraint("AK_SupplierDocuments_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_SupplierDocuments_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "supplier",
                        principalTable: "Suppliers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupplierProducts",
                schema: "supplier",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierSku = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    PurchaseUnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    LeadTimeDays = table.Column<int>(type: "int", nullable: true),
                    MinOrderQty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    IsPreferred = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierProducts", x => x.Id);
                    table.UniqueConstraint("AK_SupplierProducts_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SupplierProducts_Terms", "([LeadTimeDays] IS NULL OR [LeadTimeDays] >= 0) AND ([MinOrderQty] IS NULL OR [MinOrderQty] >= 0)");
                    table.CheckConstraint("CK_SupplierProducts_UnitPrice", "[UnitPrice] >= 0");
                    table.CheckConstraint("CK_SupplierProducts_Validity", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]");
                    table.ForeignKey(
                        name: "FK_SupplierProducts_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "catalog",
                        principalTable: "Products",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SupplierProducts_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "supplier",
                        principalTable: "Suppliers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SupplierProducts_UnitsOfMeasure_PurchaseUnitId",
                        column: x => x.PurchaseUnitId,
                        principalSchema: "catalog",
                        principalTable: "UnitsOfMeasure",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupplierPriceHistory",
                schema: "supplier",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    EffectiveAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    SourceDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierPriceHistory", x => x.Id);
                    table.UniqueConstraint("AK_SupplierPriceHistory_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.CheckConstraint("CK_SupplierPriceHistory_Source", "[Source] IN (1, 2, 3)");
                    table.CheckConstraint("CK_SupplierPriceHistory_UnitPrice", "[UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_SupplierPriceHistory_SupplierProducts_SupplierProductId",
                        column: x => x.SupplierProductId,
                        principalSchema: "supplier",
                        principalTable: "SupplierProducts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "UX_PaymentTerms_TenantId_Code",
                schema: "supplier",
                table: "PaymentTerms",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierContacts_SupplierId",
                schema: "supplier",
                table: "SupplierContacts",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierContacts_TenantId_SupplierId",
                schema: "supplier",
                table: "SupplierContacts",
                columns: new[] { "TenantId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocuments_SupplierId",
                schema: "supplier",
                table: "SupplierDocuments",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocuments_TenantId_ExpiresAt",
                schema: "supplier",
                table: "SupplierDocuments",
                columns: new[] { "TenantId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierDocuments_TenantId_SupplierId",
                schema: "supplier",
                table: "SupplierDocuments",
                columns: new[] { "TenantId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPriceHistory_SupplierProductId",
                schema: "supplier",
                table: "SupplierPriceHistory",
                column: "SupplierProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPriceHistory_TenantId_SupplierProductId_EffectiveAt",
                schema: "supplier",
                table: "SupplierPriceHistory",
                columns: new[] { "TenantId", "SupplierProductId", "EffectiveAt" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierProducts_ProductId",
                schema: "supplier",
                table: "SupplierProducts",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierProducts_PurchaseUnitId",
                schema: "supplier",
                table: "SupplierProducts",
                column: "PurchaseUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierProducts_SupplierId",
                schema: "supplier",
                table: "SupplierProducts",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "UX_SupplierProducts_TenantId_ProductId_Preferred",
                schema: "supplier",
                table: "SupplierProducts",
                columns: new[] { "TenantId", "ProductId" },
                unique: true,
                filter: "[IsPreferred] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_SupplierProducts_TenantId_SupplierId_ProductId_PurchaseUnitId",
                schema: "supplier",
                table: "SupplierProducts",
                columns: new[] { "TenantId", "SupplierId", "ProductId", "PurchaseUnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_PaymentTermId",
                schema: "supplier",
                table: "Suppliers",
                column: "PaymentTermId");

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_TenantId_Status",
                schema: "supplier",
                table: "Suppliers",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_TenantId_SupplierAccountId",
                schema: "supplier",
                table: "Suppliers",
                columns: new[] { "TenantId", "SupplierAccountId" });

            migrationBuilder.CreateIndex(
                name: "UX_Suppliers_TenantId_Code",
                schema: "supplier",
                table: "Suppliers",
                columns: new[] { "TenantId", "Code" },
                unique: true);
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
                name: "SupplierContacts",
                schema: "supplier");

            migrationBuilder.DropTable(
                name: "SupplierDocuments",
                schema: "supplier");

            migrationBuilder.DropTable(
                name: "SupplierPriceHistory",
                schema: "supplier");

            migrationBuilder.DropTable(
                name: "SupplierProducts",
                schema: "supplier");

            migrationBuilder.DropTable(
                name: "Suppliers",
                schema: "supplier");

            migrationBuilder.DropTable(
                name: "PaymentTerms",
                schema: "supplier");
        }
    }
}
