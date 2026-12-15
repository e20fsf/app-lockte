using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lockte.Hr.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hr");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "BonusRuns",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    MonthlyMultiplier = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    DailyMultiplier = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BonusRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "citext", maxLength: 4, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    EnglishTitle = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    EnglishName = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Sex = table.Column<string>(type: "citext", fixedLength: true, maxLength: 1, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    NationalId = table.Column<string>(type: "citext", maxLength: 15, nullable: true),
                    SocialSecurityNo = table.Column<string>(type: "citext", maxLength: 15, nullable: true),
                    IdCardPlace = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    IdCardIssued = table.Column<DateOnly>(type: "date", nullable: true),
                    RegisteredAddress = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CurrentAddress = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Telephone = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Nationality = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ListNo = table.Column<string>(type: "citext", maxLength: 4, nullable: true),
                    Education = table.Column<string>(type: "citext", maxLength: 12, nullable: true),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    SectionId = table.Column<int>(type: "integer", nullable: true),
                    Position = table.Column<string>(type: "citext", maxLength: 18, nullable: true),
                    Duty = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    EmployeeType = table.Column<int>(type: "integer", nullable: true),
                    Salary = table.Column<double>(type: "double precision", nullable: false),
                    DailyWage = table.Column<double>(type: "double precision", nullable: false),
                    ShiftId = table.Column<int>(type: "integer", nullable: true),
                    HotAllowance = table.Column<bool>(type: "boolean", nullable: false),
                    BankAccountTtb = table.Column<string>(type: "citext", maxLength: 10, nullable: true),
                    BankAccountKbank = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Hospital = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    ResignDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Memo = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    IsMigrationStub = table.Column<bool>(type: "boolean", nullable: false),
                    Evaluation1Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Evaluation1Score = table.Column<int>(type: "integer", nullable: true),
                    Evaluation1Grade = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    Evaluation2Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Evaluation2Score = table.Column<int>(type: "integer", nullable: true),
                    Evaluation2Grade = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    ProbationPassedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FormSigners",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ManagerTitle = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    ManagerFirstName = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    ManagerLastName = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    FactoryManagerName = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    PersonnelOfficerName = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeHouseNo = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeMoo = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeSoi = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeRoad = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeSubdistrict = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeDistrict = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficeProvince = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    OfficePhone = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceHouseNo = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceMoo = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceSoi = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceRoad = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceSubdistrict = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceDistrict = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplaceProvince = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    WorkplacePhone = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormSigners", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveEntitlements",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PersonalFirstYear = table.Column<double>(type: "double precision", nullable: false),
                    Personal = table.Column<double>(type: "double precision", nullable: false),
                    Sick = table.Column<double>(type: "double precision", nullable: false),
                    Vacation = table.Column<double>(type: "double precision", nullable: false),
                    Maternity = table.Column<double>(type: "double precision", nullable: false),
                    MaternityTotal = table.Column<double>(type: "double precision", nullable: false),
                    Military = table.Column<double>(type: "double precision", nullable: false),
                    SpecialMaternity = table.Column<double>(type: "double precision", nullable: false),
                    SpouseMaternity = table.Column<double>(type: "double precision", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveEntitlements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PayPeriods",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PayDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PartDays = table.Column<int>(type: "integer", nullable: true),
                    CompletedStep = table.Column<int>(type: "integer", nullable: false),
                    TimeCalculatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TimeCalculatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    PayCalculatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PayCalculatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    Migrated = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayPeriods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PublicHolidays",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 46, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicHolidays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SlipSigners",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Signature = table.Column<byte[]>(type: "bytea", nullable: true),
                    SignatureContentType = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SlipSigners", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeeklyHolidays",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Label = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyHolidays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WelfareRates",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Percent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WelfareRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Absences",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    WorkIn = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Remark = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Absences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Absences_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BonusResults",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BonusRunId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    LeaveDays = table.Column<double>(type: "double precision", nullable: false),
                    ServiceYears = table.Column<double>(type: "double precision", nullable: true),
                    Percent = table.Column<double>(type: "double precision", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BonusResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BonusResults_BonusRuns_BonusRunId",
                        column: x => x.BonusRunId,
                        principalSchema: "hr",
                        principalTable: "BonusRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BonusResults_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Leaves",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RecordedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FromTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    ToTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Days = table.Column<double>(type: "double precision", nullable: false),
                    Type = table.Column<string>(type: "citext", maxLength: 2, nullable: false),
                    Paid = table.Column<bool>(type: "boolean", nullable: true),
                    Remark = table.Column<string>(type: "citext", maxLength: 28, nullable: true),
                    DailyWage = table.Column<double>(type: "double precision", nullable: false),
                    Pay = table.Column<double>(type: "double precision", nullable: false),
                    Moved = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leaves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Leaves_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MissedScans",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    Time = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    Remark = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MissedScans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MissedScans_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Warnings",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    Level = table.Column<string>(type: "citext", maxLength: 1, nullable: true),
                    Remark = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    Moved = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Warnings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Warnings_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkTimes",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<string>(type: "citext", maxLength: 2, nullable: true),
                    WorkIn = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    WorkOut = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Late = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    RestMinutes = table.Column<int>(type: "integer", nullable: false),
                    Mark = table.Column<string>(type: "citext", maxLength: 2, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkTimes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkTimes_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayPeriodTimeTotals",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PayPeriodId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    Normal = table.Column<double>(type: "double precision", nullable: false),
                    PaidLeave = table.Column<double>(type: "double precision", nullable: false),
                    UnpaidLeave = table.Column<double>(type: "double precision", nullable: false),
                    Overtime = table.Column<double>(type: "double precision", nullable: false),
                    Sunday = table.Column<double>(type: "double precision", nullable: false),
                    SundayOvertime = table.Column<double>(type: "double precision", nullable: false),
                    Holiday = table.Column<double>(type: "double precision", nullable: false),
                    HolidayOvertime = table.Column<double>(type: "double precision", nullable: false),
                    PublicHolidays = table.Column<int>(type: "integer", nullable: false),
                    WeeklyHolidays = table.Column<int>(type: "integer", nullable: false),
                    WeeklyHolidaysToResign = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayPeriodTimeTotals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayPeriodTimeTotals_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayPeriodTimeTotals_PayPeriods_PayPeriodId",
                        column: x => x.PayPeriodId,
                        principalSchema: "hr",
                        principalTable: "PayPeriods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PayResults",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PayPeriodId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    EmployeeType = table.Column<int>(type: "integer", nullable: false),
                    Rate = table.Column<double>(type: "double precision", nullable: false),
                    Normal = table.Column<double>(type: "double precision", nullable: false),
                    PaidLeave = table.Column<double>(type: "double precision", nullable: false),
                    Overtime = table.Column<double>(type: "double precision", nullable: false),
                    HolidayHours = table.Column<int>(type: "integer", nullable: false),
                    PayNormal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PayOvertime = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OvertimePay = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SundayPay = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SundayOvertimePay = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    HolidayPay = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    HolidayOvertimePay = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    WelfareEmployee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    WelfareCompany = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Hot = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PublicHolidays = table.Column<int>(type: "integer", nullable: false),
                    WeeklyHolidays = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayResults_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hr",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayResults_PayPeriods_PayPeriodId",
                        column: x => x.PayPeriodId,
                        principalSchema: "hr",
                        principalTable: "PayPeriods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OvertimeSheetEntries",
                schema: "hr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkTimeId = table.Column<int>(type: "integer", nullable: false),
                    DepartmentId = table.Column<int>(type: "integer", nullable: true),
                    Memo = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    CreatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OvertimeSheetEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OvertimeSheetEntries_WorkTimes_WorkTimeId",
                        column: x => x.WorkTimeId,
                        principalSchema: "hr",
                        principalTable: "WorkTimes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Absences_Date_EmployeeId",
                schema: "hr",
                table: "Absences",
                columns: new[] { "Date", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Absences_EmployeeId",
                schema: "hr",
                table: "Absences",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_BonusResults_BonusRunId_EmployeeId",
                schema: "hr",
                table: "BonusResults",
                columns: new[] { "BonusRunId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BonusResults_EmployeeId",
                schema: "hr",
                table: "BonusResults",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_Code",
                schema: "hr",
                table: "Employees",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employees_DepartmentId",
                schema: "hr",
                table: "Employees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_Name",
                schema: "hr",
                table: "Employees",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_SectionId",
                schema: "hr",
                table: "Employees",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_ShiftId",
                schema: "hr",
                table: "Employees",
                column: "ShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveEntitlements_StartDate",
                schema: "hr",
                table: "LeaveEntitlements",
                column: "StartDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leaves_EmployeeId_FromDate",
                schema: "hr",
                table: "Leaves",
                columns: new[] { "EmployeeId", "FromDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Leaves_FromDate",
                schema: "hr",
                table: "Leaves",
                column: "FromDate");

            migrationBuilder.CreateIndex(
                name: "IX_MissedScans_Date_EmployeeId",
                schema: "hr",
                table: "MissedScans",
                columns: new[] { "Date", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_MissedScans_EmployeeId",
                schema: "hr",
                table: "MissedScans",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeSheetEntries_DepartmentId",
                schema: "hr",
                table: "OvertimeSheetEntries",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeSheetEntries_WorkTimeId",
                schema: "hr",
                table: "OvertimeSheetEntries",
                column: "WorkTimeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayPeriods_FromDate",
                schema: "hr",
                table: "PayPeriods",
                column: "FromDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayPeriodTimeTotals_EmployeeId",
                schema: "hr",
                table: "PayPeriodTimeTotals",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayPeriodTimeTotals_PayPeriodId_EmployeeId",
                schema: "hr",
                table: "PayPeriodTimeTotals",
                columns: new[] { "PayPeriodId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayResults_EmployeeId",
                schema: "hr",
                table: "PayResults",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayResults_PayPeriodId_EmployeeId",
                schema: "hr",
                table: "PayResults",
                columns: new[] { "PayPeriodId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublicHolidays_Date",
                schema: "hr",
                table: "PublicHolidays",
                column: "Date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SlipSigners_Role",
                schema: "hr",
                table: "SlipSigners",
                column: "Role",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Warnings_Date",
                schema: "hr",
                table: "Warnings",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Warnings_DepartmentId",
                schema: "hr",
                table: "Warnings",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Warnings_EmployeeId_Date",
                schema: "hr",
                table: "Warnings",
                columns: new[] { "EmployeeId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_WeeklyHolidays_Date",
                schema: "hr",
                table: "WeeklyHolidays",
                column: "Date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WelfareRates_StartDate",
                schema: "hr",
                table: "WelfareRates",
                column: "StartDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkTimes_Date_EmployeeId",
                schema: "hr",
                table: "WorkTimes",
                columns: new[] { "Date", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkTimes_EmployeeId_Date",
                schema: "hr",
                table: "WorkTimes",
                columns: new[] { "EmployeeId", "Date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Absences",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "BonusResults",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "FormSigners",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "LeaveEntitlements",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "Leaves",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "MissedScans",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "OvertimeSheetEntries",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "PayPeriodTimeTotals",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "PayResults",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "PublicHolidays",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "SlipSigners",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "Warnings",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "WeeklyHolidays",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "WelfareRates",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "BonusRuns",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "WorkTimes",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "PayPeriods",
                schema: "hr");

            migrationBuilder.DropTable(
                name: "Employees",
                schema: "hr");
        }
    }
}
