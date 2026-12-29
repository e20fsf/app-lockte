using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Web.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class UserReadOnlyPrograms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReadOnlyPrograms",
                schema: "auth",
                table: "AspNetUsers",
                type: "citext",
                nullable: false,
                defaultValue: "");

            // A user who was อ่านอย่างเดียว looks only, in every program they may open.
            migrationBuilder.Sql("""UPDATE auth."AspNetUsers" SET "ReadOnlyPrograms" = "Programs" WHERE "ReadOnly";""");

            migrationBuilder.DropColumn(
                name: "ReadOnly",
                schema: "auth",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReadOnlyPrograms",
                schema: "auth",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<bool>(
                name: "ReadOnly",
                schema: "auth",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
