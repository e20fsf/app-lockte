using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lockte.Cash.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cash");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "ExpenseTypes",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScrapBuyers",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Tel = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapBuyers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScrapItems",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScrapRemittances",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MadeOn = table.Column<DateOnly>(type: "date", nullable: false),
                    FromNo = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    ToNo = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    MadeBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapRemittances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LastRemittedReceiptNo = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExpenseLines",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    VoucherNo = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    Qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ExpenseTypeId = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpenseLines_ExpenseTypes_ExpenseTypeId",
                        column: x => x.ExpenseTypeId,
                        principalSchema: "cash",
                        principalTable: "ExpenseTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScrapReceipts",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    No = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    BuyerName = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    BuyerAddress = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    BuyerTel = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    ScrapBuyerId = table.Column<int>(type: "integer", nullable: true),
                    IsCancelled = table.Column<bool>(type: "boolean", nullable: false),
                    CancelReason = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    CancelledBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RemittanceId = table.Column<int>(type: "integer", nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapReceipts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScrapReceipts_ScrapBuyers_ScrapBuyerId",
                        column: x => x.ScrapBuyerId,
                        principalSchema: "cash",
                        principalTable: "ScrapBuyers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ScrapReceipts_ScrapRemittances_RemittanceId",
                        column: x => x.RemittanceId,
                        principalSchema: "cash",
                        principalTable: "ScrapRemittances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScrapReceiptLines",
                schema: "cash",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReceiptId = table.Column<int>(type: "integer", nullable: false),
                    Seq = table.Column<int>(type: "integer", nullable: false),
                    ItemName = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    ScrapItemId = table.Column<int>(type: "integer", nullable: true),
                    Unit = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    Qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapReceiptLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScrapReceiptLines_ScrapItems_ScrapItemId",
                        column: x => x.ScrapItemId,
                        principalSchema: "cash",
                        principalTable: "ScrapItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ScrapReceiptLines_ScrapReceipts_ReceiptId",
                        column: x => x.ReceiptId,
                        principalSchema: "cash",
                        principalTable: "ScrapReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseLines_Date_VoucherNo",
                schema: "cash",
                table: "ExpenseLines",
                columns: new[] { "Date", "VoucherNo" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseLines_ExpenseTypeId",
                schema: "cash",
                table: "ExpenseLines",
                column: "ExpenseTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTypes_Name",
                schema: "cash",
                table: "ExpenseTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrapBuyers_Name",
                schema: "cash",
                table: "ScrapBuyers",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrapItems_Name",
                schema: "cash",
                table: "ScrapItems",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrapReceiptLines_ReceiptId_Seq",
                schema: "cash",
                table: "ScrapReceiptLines",
                columns: new[] { "ReceiptId", "Seq" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrapReceiptLines_ScrapItemId",
                schema: "cash",
                table: "ScrapReceiptLines",
                column: "ScrapItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapReceipts_Date",
                schema: "cash",
                table: "ScrapReceipts",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapReceipts_No",
                schema: "cash",
                table: "ScrapReceipts",
                column: "No",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrapReceipts_RemittanceId",
                schema: "cash",
                table: "ScrapReceipts",
                column: "RemittanceId");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapReceipts_ScrapBuyerId",
                schema: "cash",
                table: "ScrapReceipts",
                column: "ScrapBuyerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExpenseLines",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "ScrapReceiptLines",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "ExpenseTypes",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "ScrapItems",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "ScrapReceipts",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "ScrapBuyers",
                schema: "cash");

            migrationBuilder.DropTable(
                name: "ScrapRemittances",
                schema: "cash");
        }
    }
}
