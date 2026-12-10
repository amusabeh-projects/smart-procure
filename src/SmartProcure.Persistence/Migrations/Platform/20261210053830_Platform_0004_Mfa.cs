using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartProcure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class Platform_0004_Mfa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "MfaLastTimeStep",
                schema: "identity",
                table: "UserAccounts",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MfaLastTimeStep",
                schema: "identity",
                table: "UserAccounts");
        }
    }
}
