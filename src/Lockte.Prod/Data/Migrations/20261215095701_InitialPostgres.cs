using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lockte.Prod.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "prod");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "BrakeTypes",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BrakeTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Molds",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    PiecesPerShot = table.Column<int>(type: "integer", nullable: true),
                    MaintenanceShots = table.Column<int>(type: "integer", nullable: true),
                    MaintenancePieces = table.Column<int>(type: "integer", nullable: true),
                    MaintenanceYears = table.Column<int>(type: "integer", nullable: true),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    Maker = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Owner = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    AluminumWeight = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Molds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductGroups",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Pattern = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductionReports",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DepartmentCode = table.Column<string>(type: "citext", maxLength: 1, nullable: false),
                    ReportDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ReportNo = table.Column<string>(type: "citext", maxLength: 8, nullable: false),
                    StockedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionReports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductModels",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductModels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductTypes",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QaDocumentTypes",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    Revision = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    Name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    DepartmentStep = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    SampleUnit = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    ResultColumns = table.Column<byte>(type: "smallint", nullable: false),
                    AttributeRanges = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    PageLayout = table.Column<byte>(type: "smallint", nullable: false),
                    Paper = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaDocumentTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QaSampleSizes",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UpTo = table.Column<int>(type: "integer", nullable: true),
                    SampleSize = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaSampleSizes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MoldCutoffs",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MoldId = table.Column<int>(type: "integer", nullable: false),
                    CutDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Cumulative = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoldCutoffs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MoldCutoffs_Molds_MoldId",
                        column: x => x.MoldId,
                        principalSchema: "prod",
                        principalTable: "Molds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MoldUsages",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MoldId = table.Column<int>(type: "integer", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Shots = table.Column<int>(type: "integer", nullable: false),
                    IsOpening = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoldUsages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MoldUsages_Molds_MoldId",
                        column: x => x.MoldId,
                        principalSchema: "prod",
                        principalTable: "Molds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Pack = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    AluminumWeight = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    BrakePadWeight = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CorkWeight = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    SteelCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    PairWeight = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    SellingPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ProductTypeId = table.Column<int>(type: "integer", nullable: true),
                    MoldId = table.Column<int>(type: "integer", nullable: true),
                    CustomerId = table.Column<int>(type: "integer", nullable: true),
                    ProducedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ModelId = table.Column<int>(type: "integer", nullable: true),
                    Barcode = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    StandardNumber = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    BrakeTypeId = table.Column<int>(type: "integer", nullable: true),
                    Size = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Formula = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    StandardModel = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_BrakeTypes_BrakeTypeId",
                        column: x => x.BrakeTypeId,
                        principalSchema: "prod",
                        principalTable: "BrakeTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Products_Molds_MoldId",
                        column: x => x.MoldId,
                        principalSchema: "prod",
                        principalTable: "Molds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Products_ProductModels_ModelId",
                        column: x => x.ModelId,
                        principalSchema: "prod",
                        principalTable: "ProductModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Products_ProductTypes_ProductTypeId",
                        column: x => x.ProductTypeId,
                        principalSchema: "prod",
                        principalTable: "ProductTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QaModelSpecs",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentTypeId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    Models = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    DocumentSequence = table.Column<int>(type: "integer", nullable: true),
                    ImageData = table.Column<byte[]>(type: "bytea", nullable: true),
                    ImageContentType = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaModelSpecs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QaModelSpecs_QaDocumentTypes_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalSchema: "prod",
                        principalTable: "QaDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionReportLines",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductionReportId = table.Column<int>(type: "integer", nullable: false),
                    LineNo = table.Column<int>(type: "integer", nullable: false),
                    MachineId = table.Column<int>(type: "integer", nullable: true),
                    ShiftId = table.Column<int>(type: "integer", nullable: true),
                    Hours = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                    MaterialLot1 = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    MaterialLot2 = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    ProductId = table.Column<int>(type: "integer", nullable: true),
                    ProductName = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    GoodQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RejectQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    TotalQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: true),
                    MoldId = table.Column<int>(type: "integer", nullable: true),
                    Lot = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    QaSelected = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionReportLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionReportLines_Molds_MoldId",
                        column: x => x.MoldId,
                        principalSchema: "prod",
                        principalTable: "Molds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionReportLines_ProductionReports_ProductionReportId",
                        column: x => x.ProductionReportId,
                        principalSchema: "prod",
                        principalTable: "ProductionReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductionReportLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "prod",
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockEntries",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    DocumentNo = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    LineNo = table.Column<int>(type: "integer", nullable: true),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: true),
                    Kind = table.Column<byte>(type: "smallint", nullable: false),
                    Remark = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    ClosedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockEntries_Products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "prod",
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QaDefects",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QaModelSpecId = table.Column<int>(type: "integer", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaDefects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QaDefects_QaModelSpecs_QaModelSpecId",
                        column: x => x.QaModelSpecId,
                        principalSchema: "prod",
                        principalTable: "QaModelSpecs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QaMeasurePoints",
                schema: "prod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QaModelSpecId = table.Column<int>(type: "integer", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    PointNo = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    Description = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    Standard = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QaMeasurePoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QaMeasurePoints_QaModelSpecs_QaModelSpecId",
                        column: x => x.QaModelSpecId,
                        principalSchema: "prod",
                        principalTable: "QaModelSpecs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BrakeTypes_Code",
                schema: "prod",
                table: "BrakeTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BrakeTypes_Name",
                schema: "prod",
                table: "BrakeTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoldCutoffs_CutDate_MoldId",
                schema: "prod",
                table: "MoldCutoffs",
                columns: new[] { "CutDate", "MoldId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoldCutoffs_MoldId",
                schema: "prod",
                table: "MoldCutoffs",
                column: "MoldId");

            migrationBuilder.CreateIndex(
                name: "IX_Molds_Code",
                schema: "prod",
                table: "Molds",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Molds_DepartmentId",
                schema: "prod",
                table: "Molds",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_MoldUsages_Day",
                schema: "prod",
                table: "MoldUsages",
                column: "Day");

            migrationBuilder.CreateIndex(
                name: "IX_MoldUsages_MoldId_Day",
                schema: "prod",
                table: "MoldUsages",
                columns: new[] { "MoldId", "Day" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductGroups_Pattern",
                schema: "prod",
                table: "ProductGroups",
                column: "Pattern",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportLines_EmployeeId",
                schema: "prod",
                table: "ProductionReportLines",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportLines_MoldId",
                schema: "prod",
                table: "ProductionReportLines",
                column: "MoldId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportLines_ProductId",
                schema: "prod",
                table: "ProductionReportLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportLines_ProductionReportId_LineNo",
                schema: "prod",
                table: "ProductionReportLines",
                columns: new[] { "ProductionReportId", "LineNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReportLines_QaSelected",
                schema: "prod",
                table: "ProductionReportLines",
                column: "QaSelected",
                filter: "\"QaSelected\"");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReports_DepartmentCode_ReportDate",
                schema: "prod",
                table: "ProductionReports",
                columns: new[] { "DepartmentCode", "ReportDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionReports_ReportNo",
                schema: "prod",
                table: "ProductionReports",
                column: "ReportNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductModels_Name",
                schema: "prod",
                table: "ProductModels",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Barcode",
                schema: "prod",
                table: "Products",
                column: "Barcode");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BrakeTypeId",
                schema: "prod",
                table: "Products",
                column: "BrakeTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Code",
                schema: "prod",
                table: "Products",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_CustomerId",
                schema: "prod",
                table: "Products",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_ModelId",
                schema: "prod",
                table: "Products",
                column: "ModelId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_MoldId",
                schema: "prod",
                table: "Products",
                column: "MoldId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_ProductTypeId",
                schema: "prod",
                table: "Products",
                column: "ProductTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductTypes_Name",
                schema: "prod",
                table: "ProductTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QaDefects_QaModelSpecId_Sequence",
                schema: "prod",
                table: "QaDefects",
                columns: new[] { "QaModelSpecId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QaDocumentTypes_Code_Revision_Name",
                schema: "prod",
                table: "QaDocumentTypes",
                columns: new[] { "Code", "Revision", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QaMeasurePoints_QaModelSpecId_Sequence",
                schema: "prod",
                table: "QaMeasurePoints",
                columns: new[] { "QaModelSpecId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QaModelSpecs_DocumentTypeId_Name",
                schema: "prod",
                table: "QaModelSpecs",
                columns: new[] { "DocumentTypeId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockEntries_DocumentNo",
                schema: "prod",
                table: "StockEntries",
                column: "DocumentNo");

            migrationBuilder.CreateIndex(
                name: "IX_StockEntries_Kind_Date",
                schema: "prod",
                table: "StockEntries",
                columns: new[] { "Kind", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_StockEntries_ProductId_ClosedOn",
                schema: "prod",
                table: "StockEntries",
                columns: new[] { "ProductId", "ClosedOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MoldCutoffs",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "MoldUsages",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "ProductGroups",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "ProductionReportLines",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "QaDefects",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "QaMeasurePoints",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "QaSampleSizes",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "StockEntries",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "ProductionReports",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "QaModelSpecs",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "Products",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "QaDocumentTypes",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "BrakeTypes",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "Molds",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "ProductModels",
                schema: "prod");

            migrationBuilder.DropTable(
                name: "ProductTypes",
                schema: "prod");
        }
    }
}
