using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Prod.Data.Migrations
{
    /// <inheritdoc />
    public partial class MachinePerLine : Migration
    {
        /// <summary>The machine moves from the head of the report to each line; the one machine of a report goes to all its lines first.</summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                schema: "prod",
                table: "ProductionReportLines",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE l SET l.MachineId = r.MachineId
                FROM prod.ProductionReportLines AS l
                JOIN prod.ProductionReports AS r ON r.Id = l.ProductionReportId
                WHERE r.MachineId IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "MachineId",
                schema: "prod",
                table: "ProductionReports");
        }

        /// <summary>Back to one machine a report: the machine of its first line that has one.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                schema: "prod",
                table: "ProductionReports",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE r SET r.MachineId = (SELECT TOP 1 l.MachineId FROM prod.ProductionReportLines AS l
                    WHERE l.ProductionReportId = r.Id AND l.MachineId IS NOT NULL ORDER BY l.LineNo)
                FROM prod.ProductionReports AS r;
                """);

            migrationBuilder.DropColumn(
                name: "MachineId",
                schema: "prod",
                table: "ProductionReportLines");
        }
    }
}
