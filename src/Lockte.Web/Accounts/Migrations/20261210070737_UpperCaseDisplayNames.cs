using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Web.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class UpperCaseDisplayNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ชื่อที่แสดงภาษาอังกฤษของ user ที่มีอยู่แล้วเป็นตัวพิมพ์ใหญ่ (Thai letters have no case)
            migrationBuilder.Sql("UPDATE [auth].[AspNetUsers] SET [DisplayName] = UPPER([DisplayName]);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
