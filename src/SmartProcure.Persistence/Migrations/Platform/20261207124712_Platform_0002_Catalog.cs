using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmartProcure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class Platform_0002_Catalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ref");

            migrationBuilder.CreateTable(
                name: "Currencies",
                schema: "ref",
                columns: table => new
                {
                    Code = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MinorUnits = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Currencies", x => x.Code);
                    table.CheckConstraint("CK_Currencies_MinorUnits", "[MinorUnits] <= 4");
                });

            migrationBuilder.CreateTable(
                name: "Industries",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Industries", x => x.Id);
                    table.CheckConstraint("CK_Industries_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "Languages",
                schema: "ref",
                columns: table => new
                {
                    Code = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsRtl = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Languages", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "ModuleDefinitions",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsCore = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleDefinitions", x => x.Id);
                    table.UniqueConstraint("UX_ModuleDefinitions_Code", x => x.Code);
                    table.CheckConstraint("CK_ModuleDefinitions_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "PlatformUsers",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformUsers", x => x.Id);
                    table.CheckConstraint("CK_PlatformUsers_Role", "[Role] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_PlatformUsers_UserAccounts_UserAccountId",
                        column: x => x.UserAccountId,
                        principalSchema: "identity",
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ReplacedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.CheckConstraint("CK_RefreshTokens_Expiry", "[ExpiresAt] > [CreatedAt]");
                    table.ForeignKey(
                        name: "FK_RefreshTokens_RefreshTokens_ReplacedById",
                        column: x => x.ReplacedById,
                        principalSchema: "identity",
                        principalTable: "RefreshTokens",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RefreshTokens_UserAccounts_UserAccountId",
                        column: x => x.UserAccountId,
                        principalSchema: "identity",
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupplierAccounts",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SystemUnits",
                schema: "ref",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Dimension = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemUnits", x => x.Id);
                    table.CheckConstraint("CK_SystemUnits_Dimension", "[Dimension] IN (1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_SystemUnits_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "VerificationTokens",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<byte>(type: "tinyint", nullable: false),
                    TokenHash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VerificationTokens", x => x.Id);
                    table.CheckConstraint("CK_VerificationTokens_Expiry", "[ExpiresAt] > [CreatedAt]");
                    table.CheckConstraint("CK_VerificationTokens_Purpose", "[Purpose] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_VerificationTokens_UserAccounts_UserAccountId",
                        column: x => x.UserAccountId,
                        principalSchema: "identity",
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Countries",
                schema: "ref",
                columns: table => new
                {
                    Code = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultCurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Code);
                    table.CheckConstraint("CK_Countries_Name_IsJson", "[Name] IS NULL OR ISJSON([Name]) = 1");
                    table.ForeignKey(
                        name: "FK_Countries_Currencies_DefaultCurrencyCode",
                        column: x => x.DefaultCurrencyCode,
                        principalSchema: "ref",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                });

            migrationBuilder.CreateTable(
                name: "IndustryTemplates",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IndustryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", maxLength: 200, nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndustryTemplates", x => x.Id);
                    table.CheckConstraint("CK_IndustryTemplates_Payload_IsJson", "[Payload] IS NULL OR ISJSON([Payload]) = 1");
                    table.CheckConstraint("CK_IndustryTemplates_Version", "[Version] >= 1");
                    table.ForeignKey(
                        name: "FK_IndustryTemplates_Industries_IndustryId",
                        column: x => x.IndustryId,
                        principalSchema: "platform",
                        principalTable: "Industries",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PermissionDefinitions",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    ModuleCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    IsPlatform = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionDefinitions", x => x.Id);
                    table.CheckConstraint("CK_PermissionDefinitions_Code", "[Code] LIKE [ModuleCode] + '.%.%'");
                    table.ForeignKey(
                        name: "FK_PermissionDefinitions_ModuleDefinitions_ModuleCode",
                        column: x => x.ModuleCode,
                        principalSchema: "platform",
                        principalTable: "ModuleDefinitions",
                        principalColumn: "Code");
                });

            migrationBuilder.CreateTable(
                name: "PlanFeatures",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModuleCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    FeatureCode = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanFeatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanFeatures_ModuleDefinitions_ModuleCode",
                        column: x => x.ModuleCode,
                        principalSchema: "platform",
                        principalTable: "ModuleDefinitions",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK_PlanFeatures_SubscriptionPlans_PlanId",
                        column: x => x.PlanId,
                        principalSchema: "platform",
                        principalTable: "SubscriptionPlans",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "ref",
                table: "Currencies",
                columns: new[] { "Code", "MinorUnits", "Name" },
                values: new object[,]
                {
                    { "AED", (byte)2, "UAE Dirham" },
                    { "BHD", (byte)3, "Bahraini Dinar" },
                    { "CHF", (byte)2, "Swiss Franc" },
                    { "CNY", (byte)2, "Yuan Renminbi" },
                    { "EGP", (byte)2, "Egyptian Pound" },
                    { "EUR", (byte)2, "Euro" },
                    { "GBP", (byte)2, "Pound Sterling" },
                    { "INR", (byte)2, "Indian Rupee" },
                    { "JOD", (byte)3, "Jordanian Dinar" },
                    { "JPY", (byte)0, "Yen" },
                    { "KWD", (byte)3, "Kuwaiti Dinar" },
                    { "OMR", (byte)3, "Omani Rial" },
                    { "PKR", (byte)2, "Pakistan Rupee" },
                    { "QAR", (byte)2, "Qatari Riyal" },
                    { "SAR", (byte)2, "Saudi Riyal" },
                    { "TRY", (byte)2, "Turkish Lira" },
                    { "USD", (byte)2, "US Dollar" }
                });

            migrationBuilder.InsertData(
                schema: "ref",
                table: "Languages",
                columns: new[] { "Code", "IsRtl", "Name" },
                values: new object[,]
                {
                    { "ar", true, "العربية" },
                    { "en", false, "English" }
                });

            migrationBuilder.InsertData(
                schema: "ref",
                table: "SystemUnits",
                columns: new[] { "Id", "Code", "Dimension", "Name" },
                values: new object[,]
                {
                    { new Guid("0d6f4a10-0001-4c00-9000-000000000001"), "PCS", (byte)1, "{\"en\":\"Piece\",\"ar\":\"\\u0642\\u0637\\u0639\\u0629\"}" },
                    { new Guid("0d6f4a10-0002-4c00-9000-000000000002"), "KG", (byte)2, "{\"en\":\"Kilogram\",\"ar\":\"\\u0643\\u064A\\u0644\\u0648\\u063A\\u0631\\u0627\\u0645\"}" },
                    { new Guid("0d6f4a10-0003-4c00-9000-000000000003"), "G", (byte)2, "{\"en\":\"Gram\",\"ar\":\"\\u063A\\u0631\\u0627\\u0645\"}" },
                    { new Guid("0d6f4a10-0004-4c00-9000-000000000004"), "L", (byte)3, "{\"en\":\"Litre\",\"ar\":\"\\u0644\\u062A\\u0631\"}" },
                    { new Guid("0d6f4a10-0005-4c00-9000-000000000005"), "ML", (byte)3, "{\"en\":\"Millilitre\",\"ar\":\"\\u0645\\u0644\\u064A\\u0644\\u062A\\u0631\"}" },
                    { new Guid("0d6f4a10-0006-4c00-9000-000000000006"), "M", (byte)4, "{\"en\":\"Metre\",\"ar\":\"\\u0645\\u062A\\u0631\"}" },
                    { new Guid("0d6f4a10-0007-4c00-9000-000000000007"), "CM", (byte)4, "{\"en\":\"Centimetre\",\"ar\":\"\\u0633\\u0646\\u062A\\u064A\\u0645\\u062A\\u0631\"}" },
                    { new Guid("0d6f4a10-0008-4c00-9000-000000000008"), "H", (byte)5, "{\"en\":\"Hour\",\"ar\":\"\\u0633\\u0627\\u0639\\u0629\"}" }
                });

            migrationBuilder.InsertData(
                schema: "ref",
                table: "Countries",
                columns: new[] { "Code", "DefaultCurrencyCode", "Name" },
                values: new object[,]
                {
                    { "AE", "AED", "{\"en\":\"United Arab Emirates\",\"ar\":\"\\u0627\\u0644\\u0625\\u0645\\u0627\\u0631\\u0627\\u062A \\u0627\\u0644\\u0639\\u0631\\u0628\\u064A\\u0629 \\u0627\\u0644\\u0645\\u062A\\u062D\\u062F\\u0629\"}" },
                    { "BH", "BHD", "{\"en\":\"Bahrain\",\"ar\":\"\\u0627\\u0644\\u0628\\u062D\\u0631\\u064A\\u0646\"}" },
                    { "CN", "CNY", "{\"en\":\"China\",\"ar\":\"\\u0627\\u0644\\u0635\\u064A\\u0646\"}" },
                    { "DE", "EUR", "{\"en\":\"Germany\",\"ar\":\"\\u0623\\u0644\\u0645\\u0627\\u0646\\u064A\\u0627\"}" },
                    { "EG", "EGP", "{\"en\":\"Egypt\",\"ar\":\"\\u0645\\u0635\\u0631\"}" },
                    { "FR", "EUR", "{\"en\":\"France\",\"ar\":\"\\u0641\\u0631\\u0646\\u0633\\u0627\"}" },
                    { "GB", "GBP", "{\"en\":\"United Kingdom\",\"ar\":\"\\u0627\\u0644\\u0645\\u0645\\u0644\\u0643\\u0629 \\u0627\\u0644\\u0645\\u062A\\u062D\\u062F\\u0629\"}" },
                    { "IN", "INR", "{\"en\":\"India\",\"ar\":\"\\u0627\\u0644\\u0647\\u0646\\u062F\"}" },
                    { "JO", "JOD", "{\"en\":\"Jordan\",\"ar\":\"\\u0627\\u0644\\u0623\\u0631\\u062F\\u0646\"}" },
                    { "KW", "KWD", "{\"en\":\"Kuwait\",\"ar\":\"\\u0627\\u0644\\u0643\\u0648\\u064A\\u062A\"}" },
                    { "OM", "OMR", "{\"en\":\"Oman\",\"ar\":\"\\u0639\\u064F\\u0645\\u0627\\u0646\"}" },
                    { "PK", "PKR", "{\"en\":\"Pakistan\",\"ar\":\"\\u0628\\u0627\\u0643\\u0633\\u062A\\u0627\\u0646\"}" },
                    { "QA", "QAR", "{\"en\":\"Qatar\",\"ar\":\"\\u0642\\u0637\\u0631\"}" },
                    { "SA", "SAR", "{\"en\":\"Saudi Arabia\",\"ar\":\"\\u0627\\u0644\\u0645\\u0645\\u0644\\u0643\\u0629 \\u0627\\u0644\\u0639\\u0631\\u0628\\u064A\\u0629 \\u0627\\u0644\\u0633\\u0639\\u0648\\u062F\\u064A\\u0629\"}" },
                    { "TR", "TRY", "{\"en\":\"T\\u00FCrkiye\",\"ar\":\"\\u062A\\u0631\\u0643\\u064A\\u0627\"}" },
                    { "US", "USD", "{\"en\":\"United States\",\"ar\":\"\\u0627\\u0644\\u0648\\u0644\\u0627\\u064A\\u0627\\u062A \\u0627\\u0644\\u0645\\u062A\\u062D\\u062F\\u0629\"}" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserAccounts_PreferredLanguage",
                schema: "identity",
                table: "UserAccounts",
                column: "PreferredLanguage");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_BaseCurrencyCode",
                schema: "platform",
                table: "Tenants",
                column: "BaseCurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_DefaultLanguage",
                schema: "platform",
                table: "Tenants",
                column: "DefaultLanguage");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_IndustryId",
                schema: "platform",
                table: "Tenants",
                column: "IndustryId");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_DefaultCurrencyCode",
                schema: "ref",
                table: "Countries",
                column: "DefaultCurrencyCode");

            migrationBuilder.CreateIndex(
                name: "UX_Industries_Code",
                schema: "platform",
                table: "Industries",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_IndustryTemplates_IndustryId_Version",
                schema: "platform",
                table: "IndustryTemplates",
                columns: new[] { "IndustryId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionDefinitions_ModuleCode",
                schema: "platform",
                table: "PermissionDefinitions",
                column: "ModuleCode");

            migrationBuilder.CreateIndex(
                name: "UX_PermissionDefinitions_Code",
                schema: "platform",
                table: "PermissionDefinitions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanFeatures_ModuleCode",
                schema: "platform",
                table: "PlanFeatures",
                column: "ModuleCode");

            migrationBuilder.CreateIndex(
                name: "UX_PlanFeatures_PlanId_ModuleCode_FeatureCode",
                schema: "platform",
                table: "PlanFeatures",
                columns: new[] { "PlanId", "ModuleCode", "FeatureCode" },
                unique: true,
                filter: "[FeatureCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_PlatformUsers_UserAccountId",
                schema: "platform",
                table: "PlatformUsers",
                column: "UserAccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_ReplacedById",
                schema: "identity",
                table: "RefreshTokens",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TenantId",
                schema: "identity",
                table: "RefreshTokens",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserAccountId_FamilyId",
                schema: "identity",
                table: "RefreshTokens",
                columns: new[] { "UserAccountId", "FamilyId" });

            migrationBuilder.CreateIndex(
                name: "UX_RefreshTokens_TokenHash",
                schema: "identity",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_SupplierAccounts_NormalizedEmail",
                schema: "identity",
                table: "SupplierAccounts",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_SystemUnits_Code",
                schema: "ref",
                table: "SystemUnits",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VerificationTokens_UserAccountId_Purpose",
                schema: "identity",
                table: "VerificationTokens",
                columns: new[] { "UserAccountId", "Purpose" });

            migrationBuilder.CreateIndex(
                name: "UX_VerificationTokens_TokenHash",
                schema: "identity",
                table: "VerificationTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Currencies_BaseCurrencyCode",
                schema: "platform",
                table: "Tenants",
                column: "BaseCurrencyCode",
                principalSchema: "ref",
                principalTable: "Currencies",
                principalColumn: "Code");

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Industries_IndustryId",
                schema: "platform",
                table: "Tenants",
                column: "IndustryId",
                principalSchema: "platform",
                principalTable: "Industries",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Languages_DefaultLanguage",
                schema: "platform",
                table: "Tenants",
                column: "DefaultLanguage",
                principalSchema: "ref",
                principalTable: "Languages",
                principalColumn: "Code");

            migrationBuilder.AddForeignKey(
                name: "FK_UserAccounts_Languages_PreferredLanguage",
                schema: "identity",
                table: "UserAccounts",
                column: "PreferredLanguage",
                principalSchema: "ref",
                principalTable: "Languages",
                principalColumn: "Code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Currencies_BaseCurrencyCode",
                schema: "platform",
                table: "Tenants");

            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Industries_IndustryId",
                schema: "platform",
                table: "Tenants");

            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Languages_DefaultLanguage",
                schema: "platform",
                table: "Tenants");

            migrationBuilder.DropForeignKey(
                name: "FK_UserAccounts_Languages_PreferredLanguage",
                schema: "identity",
                table: "UserAccounts");

            migrationBuilder.DropTable(
                name: "Countries",
                schema: "ref");

            migrationBuilder.DropTable(
                name: "IndustryTemplates",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "Languages",
                schema: "ref");

            migrationBuilder.DropTable(
                name: "PermissionDefinitions",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "PlanFeatures",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "PlatformUsers",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "RefreshTokens",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "SupplierAccounts",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "SystemUnits",
                schema: "ref");

            migrationBuilder.DropTable(
                name: "VerificationTokens",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "Currencies",
                schema: "ref");

            migrationBuilder.DropTable(
                name: "Industries",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "ModuleDefinitions",
                schema: "platform");

            migrationBuilder.DropIndex(
                name: "IX_UserAccounts_PreferredLanguage",
                schema: "identity",
                table: "UserAccounts");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_BaseCurrencyCode",
                schema: "platform",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_DefaultLanguage",
                schema: "platform",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_IndustryId",
                schema: "platform",
                table: "Tenants");
        }
    }
}
