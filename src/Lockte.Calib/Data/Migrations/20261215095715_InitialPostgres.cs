using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lockte.Calib.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "calib");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "CalibrationProviders",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SupplierId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalibrationProviders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Instruments",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    RegisteredOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Maker = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    Range = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Resolution = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Limit = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Unit = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    StandardUsed = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CalibratorEmployeeId = table.Column<int>(type: "integer", nullable: true),
                    ProviderSupplierId = table.Column<int>(type: "integer", nullable: true),
                    Axis = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    ManualNo = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Note = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Instruments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JigImages",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContentType = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Sha256 = table.Column<string>(type: "citext", maxLength: 64, nullable: false),
                    Data = table.Column<byte[]>(type: "bytea", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JigImages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StickerWidthCm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    StickerHeightCm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    PlanExternalMonth = table.Column<int>(type: "integer", nullable: false, defaultValue: 7),
                    PlanInternalMonth = table.Column<int>(type: "integer", nullable: false, defaultValue: 8),
                    PlanResponsible = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "QA"),
                    PlanReviewer = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "QMR"),
                    PlanNote = table.Column<string>(type: "citext", maxLength: 1000, nullable: false, defaultValue: "เครื่องทดสอบแรงเสียดทาน สอบเทียบที่โรงงาน มีรายละเอียดดังนี้ 1.ความเร็วรอบมอเตอร์ 500 rpm 2.ตัวควบคุมอุณหภูมิ (temp control) 100,150,200,250,300,350°C 3. แรงกด 125 Kgs."),
                    ExternalRegisterNote = table.Column<string>(type: "citext", maxLength: 1000, nullable: false, defaultValue: "เครื่องทดสอบแรงเสียดทาน สอบเทียบที่โรงงาน มีรายละเอียดดังนี้ 1.ความเร็วรอบมอเตอร์ 500 rpm 2.ตัวควบคุมอุณหภูมิ (temp control) 100,150,200,250 3. แรงกด 125 Kgs."),
                    PressureGaugeName = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "Pressure Gauge"),
                    PressureGaugeRange = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "50 - 150 Kg/cm²"),
                    PressureGaugeLimit = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "±10 kg/cm²"),
                    TempControlName = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "Temp Control"),
                    TempControlRange = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "190 - 210 °C"),
                    TempControlLimit = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: "±10 °C"),
                    ManualCaliper = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: ""),
                    ManualScale = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: ""),
                    ManualPressureGauge = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: ""),
                    ManualTempControl = table.Column<string>(type: "citext", maxLength: 100, nullable: false, defaultValue: ""),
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
                name: "InstrumentMachines",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InstrumentId = table.Column<int>(type: "integer", nullable: false),
                    MachineId = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstrumentMachines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstrumentMachines_Instruments_InstrumentId",
                        column: x => x.InstrumentId,
                        principalSchema: "calib",
                        principalTable: "Instruments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JigInspectionSheets",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ModelKey = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    DocumentKey = table.Column<string>(type: "citext", maxLength: 40, nullable: false),
                    DocumentNo = table.Column<int>(type: "integer", nullable: false),
                    ImageId = table.Column<int>(type: "integer", nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JigInspectionSheets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JigInspectionSheets_JigImages_ImageId",
                        column: x => x.ImageId,
                        principalSchema: "calib",
                        principalTable: "JigImages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JigInspectionPoints",
                schema: "calib",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SheetId = table.Column<int>(type: "integer", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Label = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Value = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    Tolerance = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ToleranceValue = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JigInspectionPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JigInspectionPoints_JigInspectionSheets_SheetId",
                        column: x => x.SheetId,
                        principalSchema: "calib",
                        principalTable: "JigInspectionSheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CalibrationProviders_SupplierId",
                schema: "calib",
                table: "CalibrationProviders",
                column: "SupplierId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentMachines_InstrumentId_MachineId",
                schema: "calib",
                table: "InstrumentMachines",
                columns: new[] { "InstrumentId", "MachineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Instruments_Code",
                schema: "calib",
                table: "Instruments",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Instruments_Kind",
                schema: "calib",
                table: "Instruments",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_JigImages_Sha256",
                schema: "calib",
                table: "JigImages",
                column: "Sha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JigInspectionPoints_SheetId_SortOrder",
                schema: "calib",
                table: "JigInspectionPoints",
                columns: new[] { "SheetId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_JigInspectionSheets_DocumentKey",
                schema: "calib",
                table: "JigInspectionSheets",
                column: "DocumentKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JigInspectionSheets_ImageId",
                schema: "calib",
                table: "JigInspectionSheets",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_JigInspectionSheets_Type_ModelKey",
                schema: "calib",
                table: "JigInspectionSheets",
                columns: new[] { "Type", "ModelKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CalibrationProviders",
                schema: "calib");

            migrationBuilder.DropTable(
                name: "InstrumentMachines",
                schema: "calib");

            migrationBuilder.DropTable(
                name: "JigInspectionPoints",
                schema: "calib");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "calib");

            migrationBuilder.DropTable(
                name: "Instruments",
                schema: "calib");

            migrationBuilder.DropTable(
                name: "JigInspectionSheets",
                schema: "calib");

            migrationBuilder.DropTable(
                name: "JigImages",
                schema: "calib");
        }
    }
}
