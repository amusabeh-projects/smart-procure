using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SmartProcure.Persistence.Security;

#nullable disable

namespace SmartProcure.Persistence.Migrations.App
{
    /// <inheritdoc />
    public partial class App_0009_MemberJoinedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            UpTables(migrationBuilder);
            migrationBuilder.ApplyTenantSecurity();
        }

        private static void UpTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "JoinedAt",
                schema: "org",
                table: "OrganizationUsers",
                type: "datetime2(3)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'[security].[TenantIsolation]') IS NOT NULL DROP SECURITY POLICY [security].[TenantIsolation];");
            DownTables(migrationBuilder);
        }

        private static void DownTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "JoinedAt",
                schema: "org",
                table: "OrganizationUsers");
        }
    }
}
