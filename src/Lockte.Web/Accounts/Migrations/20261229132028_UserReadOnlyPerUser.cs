using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Web.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class UserReadOnlyPerUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ReadOnly",
                schema: "auth",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Whoever looked only in any program stays อ่านอย่างเดียว: never give back more than they had.
            migrationBuilder.Sql("""UPDATE auth."AspNetUsers" SET "ReadOnly" = TRUE WHERE "ReadOnlyPrograms" <> '';""");

            migrationBuilder.DropColumn(
                name: "ReadOnlyPrograms",
                schema: "auth",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReadOnly",
                schema: "auth",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<string>(
                name: "ReadOnlyPrograms",
                schema: "auth",
                table: "AspNetUsers",
                type: "citext",
                nullable: false,
                defaultValue: "");
        }
    }
}
