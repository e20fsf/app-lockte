using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lockte.Web.Audit.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "audit");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "History",
                schema: "audit",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Table = table.Column<string>(type: "citext", maxLength: 128, nullable: true),
                    RowKey = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    Action = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    Column = table.Column<string>(type: "citext", maxLength: 128, nullable: true),
                    OldValue = table.Column<string>(type: "citext", nullable: true),
                    NewValue = table.Column<string>(type: "citext", nullable: true),
                    Detail = table.Column<string>(type: "citext", nullable: true),
                    RowCount = table.Column<int>(type: "integer", nullable: true),
                    ChangeSet = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_History", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_History_At",
                schema: "audit",
                table: "History",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_History_Table_RowKey",
                schema: "audit",
                table: "History",
                columns: new[] { "Table", "RowKey" });

            migrationBuilder.CreateIndex(
                name: "IX_History_UserName",
                schema: "audit",
                table: "History",
                column: "UserName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "History",
                schema: "audit");
        }
    }
}
