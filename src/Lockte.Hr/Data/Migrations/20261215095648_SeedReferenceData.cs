using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Lockte.Hr.Data;

#nullable disable

namespace Lockte.Hr.Data.Migrations
{
    /// <summary>
    /// The reference data the SQL Server migrations seeded (made again 15/12/2569 for PostgreSQL from a database freshly built by
    /// those migrations): hr.FormSigners, hr.WelfareRates. A database moved from SQL Server gets its rows from the copy instead.
    /// </summary>
    [DbContext(typeof(HrDbContext))]
    [Migration("20261215095648_SeedReferenceData")]
    public partial class SeedReferenceData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO "hr"."FormSigners" ("Id","ManagerTitle","ManagerFirstName","ManagerLastName","FactoryManagerName","PersonnelOfficerName","CreatedBy","CreatedAt","UpdatedBy","UpdatedAt","OfficeDistrict","OfficeHouseNo","OfficeMoo","OfficePhone","OfficeProvince","OfficeRoad","OfficeSoi","OfficeSubdistrict","WorkplaceDistrict","WorkplaceHouseNo","WorkplaceMoo","WorkplacePhone","WorkplaceProvince","WorkplaceRoad","WorkplaceSoi","WorkplaceSubdistrict") VALUES
(1, NULL, NULL, NULL, NULL, NULL, 'system', '2026-12-15T16:53:41.1432932+07:00'::timestamptz, 'system', '2026-12-15T16:53:41.1473728+07:00'::timestamptz, 'บางรัก', '97', NULL, '02-2336002-3', 'กรุงเทพฯ', 'สีลม', 'สีลม 9', 'สีลม', 'กระทุ่มแบน', '85/36', NULL, '024204554', 'สมุทรสาคร', 'พุทธมณฑลสาย 5', 'สุขาภิบาล 2', 'อ้อมน้อย');
SELECT setval(pg_get_serial_sequence('"hr"."FormSigners"', 'Id'), (SELECT MAX("Id") FROM "hr"."FormSigners"));
INSERT INTO "hr"."WelfareRates" ("Id","StartDate","EndDate","Percent","CreatedBy","CreatedAt","UpdatedBy","UpdatedAt") VALUES
(1, '2027-01-01', '2031-09-30', 0.25, 'system', '2026-11-13T00:00:00.0000000+07:00'::timestamptz, 'system', '2026-11-13T00:00:00.0000000+07:00'::timestamptz),
(2, '2031-10-01', NULL, 0.5, 'system', '2026-11-13T00:00:00.0000000+07:00'::timestamptz, 'system', '2026-11-13T00:00:00.0000000+07:00'::timestamptz);
SELECT setval(pg_get_serial_sequence('"hr"."WelfareRates"', 'Id'), (SELECT MAX("Id") FROM "hr"."WelfareRates"));
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE FROM "hr"."WelfareRates";
DELETE FROM "hr"."FormSigners";
""");
        }
    }
}
