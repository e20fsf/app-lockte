using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Purch.Data.Migrations
{
    /// <inheritdoc />
    public partial class LineCancelReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReceivingCancelReason",
                schema: "purch",
                table: "PurchaseOrderLines",
                type: "citext",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReceivingCancelledAt",
                schema: "purch",
                table: "PurchaseOrderLines",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceivingCancelledBy",
                schema: "purch",
                table: "PurchaseOrderLines",
                type: "citext",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceivingCancelReason",
                schema: "purch",
                table: "PurchaseOrderLines");

            migrationBuilder.DropColumn(
                name: "ReceivingCancelledAt",
                schema: "purch",
                table: "PurchaseOrderLines");

            migrationBuilder.DropColumn(
                name: "ReceivingCancelledBy",
                schema: "purch",
                table: "PurchaseOrderLines");
        }
    }
}
