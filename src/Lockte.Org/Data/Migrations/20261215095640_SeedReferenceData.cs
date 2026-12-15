using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Lockte.Org.Data;

#nullable disable

namespace Lockte.Org.Data.Migrations
{
    /// <summary>
    /// The reference data the SQL Server migrations seeded (made again 15/12/2569 for PostgreSQL from a database freshly built by
    /// those migrations): org.Shifts. A database moved from SQL Server gets its rows from the copy instead.
    /// </summary>
    [DbContext(typeof(OrgDbContext))]
    [Migration("20261215095640_SeedReferenceData")]
    public partial class SeedReferenceData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO "org"."Shifts" ("Id","Code","WorkIn","WorkOut","BreakStart","BreakEnd","OvertimeIn","OvertimeOut","RestMinutes","CreatedBy","CreatedAt","UpdatedBy","UpdatedAt") VALUES
(1, 'A', '08:00:00', '17:00:00', '12:00:00', '13:00:00', '17:20:00', '20:10:00', 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz),
(2, 'B', '20:10:00', '05:10:00', '00:10:00', '01:10:00', '05:30:00', '08:10:00', 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz),
(3, 'C', '08:00:00', '17:00:00', '12:00:00', '13:00:00', '17:20:00', '20:10:00', 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz),
(4, 'D', '08:00:00', '17:00:00', '12:00:00', '13:00:00', '17:20:00', '20:10:00', 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz),
(5, 'E', '08:00:00', '17:00:00', '12:00:00', '13:00:00', NULL, NULL, 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz),
(6, 'F', '17:00:00', '02:00:00', '21:00:00', '22:00:00', NULL, NULL, 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz),
(7, 'G', '08:00:00', '17:00:00', '12:00:00', '13:00:00', '17:20:00', '20:10:00', 60, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz, 'system', '2026-12-15T16:53:35.9150183+07:00'::timestamptz);
SELECT setval(pg_get_serial_sequence('"org"."Shifts"', 'Id'), (SELECT MAX("Id") FROM "org"."Shifts"));
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE FROM "org"."Shifts";
""");
        }
    }
}
