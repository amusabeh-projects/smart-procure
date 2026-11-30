using Microsoft.EntityFrameworkCore.Migrations;
using SmartProcure.Persistence.Security;

#nullable disable

namespace SmartProcure.Persistence.Migrations.App
{
    /// <inheritdoc />
    public partial class App_0003_TenantSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.ApplyTenantSecurity();

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'[security].[TenantIsolation]') IS NOT NULL DROP SECURITY POLICY [security].[TenantIsolation];");

        }
    }
}
