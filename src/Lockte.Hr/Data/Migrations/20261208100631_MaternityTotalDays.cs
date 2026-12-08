using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Hr.Data.Migrations
{
    /// <inheritdoc />
    public partial class MaternityTotalDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "MaternityTotal",
                schema: "hr",
                table: "LeaveEntitlements",
                type: "float",
                nullable: false,
                defaultValue: 120.0); // ranges saved before this take the 120 days of the law
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaternityTotal",
                schema: "hr",
                table: "LeaveEntitlements");
        }
    }
}
