using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Lockte.Prod.Data;

#nullable disable

namespace Lockte.Prod.Data.Migrations
{
    /// <summary>
    /// The reference data the SQL Server migrations seeded (made again 15/12/2569 for PostgreSQL from a database freshly built by
    /// those migrations): prod.QaSampleSizes. A database moved from SQL Server gets its rows from the copy instead.
    /// </summary>
    [DbContext(typeof(ProdDbContext))]
    [Migration("20261215095702_SeedReferenceData")]
    public partial class SeedReferenceData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO "prod"."QaSampleSizes" ("Id","UpTo","SampleSize","CreatedBy","CreatedAt","UpdatedBy","UpdatedAt") VALUES
(1, 50, 5, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(2, 150, 20, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(3, 280, 32, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(4, 500, 50, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(5, 1200, 80, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(6, 3200, 125, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(7, 10000, 200, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(8, 35000, 315, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz),
(9, NULL, 500, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz, 'system', '2026-12-15T16:53:44.9486788+07:00'::timestamptz);
SELECT setval(pg_get_serial_sequence('"prod"."QaSampleSizes"', 'Id'), (SELECT MAX("Id") FROM "prod"."QaSampleSizes"));
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE FROM "prod"."QaSampleSizes";
""");
        }
    }
}
