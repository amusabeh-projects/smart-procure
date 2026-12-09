using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartProcure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class Platform_0003_Auth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "identity",
                table: "VerificationTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                schema: "identity",
                table: "UserAccounts",
                type: "varchar(500)",
                unicode: false,
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(500)",
                oldUnicode: false,
                oldMaxLength: 500);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSignInAt",
                schema: "identity",
                table: "UserAccounts",
                type: "datetime2(3)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AbsoluteExpiresAt",
                schema: "identity",
                table: "RefreshTokens",
                type: "datetime2(3)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "IpAddress",
                schema: "identity",
                table: "RefreshTokens",
                type: "varchar(45)",
                unicode: false,
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastUsedAt",
                schema: "identity",
                table: "RefreshTokens",
                type: "datetime2(3)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserAgent",
                schema: "identity",
                table: "RefreshTokens",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MfaRecoveryCodes",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodeHash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MfaRecoveryCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MfaRecoveryCodes_UserAccounts_UserAccountId",
                        column: x => x.UserAccountId,
                        principalSchema: "identity",
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SignInEvents",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Succeeded = table.Column<bool>(type: "bit", nullable: false),
                    FailureReason = table.Column<byte>(type: "tinyint", nullable: true),
                    MfaUsed = table.Column<bool>(type: "bit", nullable: false),
                    IpAddress = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignInEvents", x => x.Id);
                    table.CheckConstraint("CK_SignInEvents_FailureReason", "([Succeeded] = 1 AND [FailureReason] IS NULL) OR ([Succeeded] = 0 AND [FailureReason] BETWEEN 1 AND 7)");
                    table.ForeignKey(
                        name: "FK_SignInEvents_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "Tenants",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SignInEvents_UserAccounts_UserAccountId",
                        column: x => x.UserAccountId,
                        principalSchema: "identity",
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_VerificationTokens_TenantId",
                schema: "identity",
                table: "VerificationTokens",
                column: "TenantId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RefreshTokens_Absolute",
                schema: "identity",
                table: "RefreshTokens",
                sql: "[ExpiresAt] <= [AbsoluteExpiresAt]");

            migrationBuilder.CreateIndex(
                name: "UX_MfaRecoveryCodes_UserAccountId_CodeHash",
                schema: "identity",
                table: "MfaRecoveryCodes",
                columns: new[] { "UserAccountId", "CodeHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SignInEvents_OccurredAt",
                schema: "identity",
                table: "SignInEvents",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_SignInEvents_TenantId",
                schema: "identity",
                table: "SignInEvents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SignInEvents_UserAccountId_OccurredAt",
                schema: "identity",
                table: "SignInEvents",
                columns: new[] { "UserAccountId", "OccurredAt" },
                descending: new[] { false, true });

            migrationBuilder.AddForeignKey(
                name: "FK_VerificationTokens_Tenants_TenantId",
                schema: "identity",
                table: "VerificationTokens",
                column: "TenantId",
                principalSchema: "platform",
                principalTable: "Tenants",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VerificationTokens_Tenants_TenantId",
                schema: "identity",
                table: "VerificationTokens");

            migrationBuilder.DropTable(
                name: "MfaRecoveryCodes",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "SignInEvents",
                schema: "identity");

            migrationBuilder.DropIndex(
                name: "IX_VerificationTokens_TenantId",
                schema: "identity",
                table: "VerificationTokens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RefreshTokens_Absolute",
                schema: "identity",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "identity",
                table: "VerificationTokens");

            migrationBuilder.DropColumn(
                name: "LastSignInAt",
                schema: "identity",
                table: "UserAccounts");

            migrationBuilder.DropColumn(
                name: "AbsoluteExpiresAt",
                schema: "identity",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "IpAddress",
                schema: "identity",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "LastUsedAt",
                schema: "identity",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "UserAgent",
                schema: "identity",
                table: "RefreshTokens");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHash",
                schema: "identity",
                table: "UserAccounts",
                type: "varchar(500)",
                unicode: false,
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "varchar(500)",
                oldUnicode: false,
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
