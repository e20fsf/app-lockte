using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lockte.Calib.Data.Migrations
{
    /// <inheritdoc />
    public partial class JigGrindingPoints068168 : Migration
    {
        /// <summary>
        /// JIG กรอ 068 และ 168 ได้แค่จุด P1: <c>JigGrindingSheets068168</c> ใส่ทีละจุดโดยมีเงื่อนไข "แบบนี้ยังไม่มีจุด" จุดที่ 2 และ 3 จึงถูกข้าม
        /// ที่นี่ใส่ P2, P3 ในคำสั่งเดียว เฉพาะแบบที่มีแต่ P1 (แบบที่ QA เติมหรือแก้เองแล้วไม่แตะ) รันซ้ำได้
        /// </summary>
        public const string RepairSql = """
            INSERT INTO calib.JigInspectionPoints (SheetId, SortOrder, Label, Kind, [Value], Tolerance, ToleranceValue, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
            SELECT s.Id, v.SortOrder, v.Label, v.Kind, v.[Value], N'PlusMinus', 0.20, N'system', SYSDATETIMEOFFSET(), N'system', SYSDATETIMEOFFSET()
            FROM calib.JigInspectionSheets s
            JOIN (VALUES (N'068', 2, N'P2', N'Length', 20.00), (N'068', 3, N'P3', N'Wide', 6.00),
                         (N'168', 2, N'P2', N'Length', 21.20), (N'168', 3, N'P3', N'Wide', 12.00)) v (ModelKey, SortOrder, Label, Kind, [Value])
              ON v.ModelKey = s.ModelKey
            WHERE s.[Type] = N'Grinding'
              AND EXISTS (SELECT 1 FROM calib.JigInspectionPoints x WHERE x.SheetId = s.Id AND x.Label = N'P1')
              AND NOT EXISTS (SELECT 1 FROM calib.JigInspectionPoints x WHERE x.SheetId = s.Id AND x.Label <> N'P1');
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(RepairSql);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
