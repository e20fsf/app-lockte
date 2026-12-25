using MudBlazor;
namespace Lockte.Web.Menus;

/// <summary>
/// โครงเมนูเดิมของ <c>พนักงาน.accdb</c> (Switchboard) ตาม <c>specs/employee/screens.md</c> "แผนผังเมนู" — same pages,
/// order and "กลับเมนูเดิม" targets, including ⚠ oddities (เมนูหลัก "เวลาทำงาน" opens เมนู 7, เมนู 3 returns to เมนู 7).
/// Labels use the <c>CONTEXT.md</c> terms where the legacy ones are listed as _Avoid_ (ตัด WEEK → ปิดงวดค่าแรง,
/// บรรจุ → ผ่านทดลองงาน); the legacy labels stay in screens.md.
/// Left out as decided in #41/#14: ย้ายข้อมูลการทำงาน (SCR-60 of เมนู 3), ลบข้อมูลปีที่แล้ว (SCR-62), จบโปรแกรม, and menu pages 8
/// and 16 which no item opens. ย้ายข้อมูลการลางาน / ใบเตือน of เมนู 4 are back since UAT 10 (แก้ครั้งที่ 10), with ตั้งค่าสิทธิ์วันลา.
/// </summary>
public static class EmployeeMenu
{
    public const int Main = ProgramMenu.Main;

    public static string HrefOf(int number) => Menu.HrefOf(number);

    // Menu pages stay at menu/n, as before the ORDER program joined the app; the main menu moved from "/" to "hr".
    public static ProgramMenu Menu { get; } = new("hr", "พนักงานและค่าแรง", Icons.Material.Filled.People, "hr", "menu", "hr",
    [
        new(1, "เมนูหลัก", null,
        [
            new("ข้อมูลพนักงาน", SubMenu: 2),
            new("เวลาทำงาน", SubMenu: 7),
            new("การลางานและใบเตือน", SubMenu: 4),
            new("ปิดงวดค่าแรง", SubMenu: 12),
            new("พิมพ์ใบลางาน, ใบลาออกและทะเบียนผู้ประกันสังคม", SubMenu: 18),
            new("การประเมินผลพนักงาน", SubMenu: 11),
            // เลขเอกสารควบคุม (#52) is no longer a menu item (UAT-6, #282): the legacy had none; the page /document-numbers stays by its URL.
        ]),
        new(2, "ข้อมูลพนักงาน", 1,
        [
            new("เพิ่มข้อมูลพนักงาน", Code: "SCR-02", Page: "hr/employees/new"),
            new("แก้ไขข้อมูลพนักงาน", Code: "SCR-03", Page: "hr/employees"),
            new("พนักงานยังไม่ผ่านทดลองงาน", Code: "RPT-20", Page: "reports/hr/employees/on-probation", NewTab: true),
            new("พิมพ์รายชื่อพนักงาน", Code: "SCR-04", Page: "hr/employees/lists"),
            new("เพิ่มและแก้ไขรายชื่อแผนก", Code: "SCR-05", Page: "org/departments"),
            new("พิมพ์หนังสือรับรอง, เกษียณและปลดออก", SubMenu: 19),
            new("พิมพ์ใบอนุมัติผ่านทดลองงาน", Code: "SCR-06", Page: "hr/employees/probation-approval"),
            // #399: the print buttons of the legacy EMPLO form as menu items: pick an employee, then print (ViewPay, ADR 0004).
            new("พิมพ์แบบ คร.2", Code: "RPT-57", Page: "hr/employees/print/kor2"),
            new("พิมพ์สัญญาจ้างรายวัน", Code: "RPT-56-daily", Page: "hr/employees/print/daily"),
            new("พิมพ์สัญญาจ้างรายเดือน", Code: "RPT-56-monthly", Page: "hr/employees/print/monthly"),
            new("พิมพ์ฟอร์มการรับพนักงาน", Code: "RPT-56-hiring", Page: "hr/employees/print/hiring"),
        ]),
        new(7, "วันอาทิตย์และวันหยุด", 1,
        [
            new("บันทึกการทำงาน", SubMenu: 3),
            new("พิมพ์ใบขออนุมัติทำล่วงเวลา", Code: "SCR-14", Page: "hr/time/overtime-sheet"),
            new("เพิ่มและแก้ไขวันอาทิตย์", Code: "SCR-15", Page: "hr/calendar/weekly"),
            new("เพิ่มและแก้ไขวันหยุด", Code: "SCR-16", Page: "hr/calendar/holidays"),
            new("รายงานทำล่วงเวลาจริง", Code: "RPT-14", Page: "hr/reports/overtime"),
            new("รายงานการมาทำงาน", Code: "RPT-15", Page: "hr/reports/attendance"),
        ]),
        new(3, "เวลาทำงาน", 7,
        [
            new("บันทึก, แก้ไขและพิมพ์รายงานพนักงานไม่มาทำงาน", Code: "SCR-10", Page: "hr/time/absences"),
            new("บันทึกเวลาทำงานให้ทุกคน", Code: "SCR-11", Page: "hr/time/normal"),
            new("บันทึกเวลาทำงาน, OT, วันอาทิตย์และวันหยุด", Code: "SCR-12", Page: "hr/time/entry"),
            new("แก้ไขและลบเวลาทำงาน", Code: "SCR-13", Page: "hr/time/edit"),
            new("รายงานพนักงานที่มาทำงานสาย", Code: "RPT-12", Page: "hr/reports/late"),
            new("รายงานสรุปชั่วโมงทำงาน", Code: "RPT-13", Page: "hr/reports/work-hours"),
            new("บันทึกและพิมพ์รายงานพนักงานสแกนนิ้วไม่ติดหรือไม่ได้สแกนนิ้ว", Code: "SCR-10-SCAN", Page: "hr/time/missed-scans", IsNew: true), // แก้ครั้งที่ 18, not in the legacy
        ]),
        new(4, "การลางานและใบเตือน", 1,
        [
            new("บันทึกและแก้ไขการลางาน", Code: "SCR-30", Page: "hr/leave"),
            new("พิมพ์รายงานการลางาน", SubMenu: 17),
            new("ลบข้อมูลการลางาน", Code: "SCR-31", Page: "hr/leave/delete"),
            new("ย้ายข้อมูลการลางาน", Code: "SCR-60-leave", Page: "hr/leave/move"),
            new("บันทึกและแก้ไขใบเตือน", Code: "SCR-32", Page: "hr/warnings"),
            new("พิมพ์รายงานใบเตือน", Code: "RPT-30", Page: "hr/reports/warnings"),
            new("ย้ายข้อมูลใบเตือน", Code: "SCR-60-warnings", Page: "hr/warnings/move"),
            new("ตั้งค่าสิทธิ์วันลา", Code: "SETTINGS-LEAVE", Page: "hr/leave-entitlements", IsNew: true),
        ]),
        new(17, "พิมพ์รายงานการลางาน", 4,
        [
            new("พิมพ์ลางานทั้งแผนก", Code: "RPT-31", Page: "hr/reports/leave-department"),
            new("พิมพ์ลางานรายบุคคล", Code: "RPT-32", Page: "hr/reports/leave-employee"),
            new("พิมพ์สรุปการลางาน", Code: "RPT-33", Page: "hr/reports/leave-summary"),
            new("พิมพ์พนักงานขาดงาน", Code: "RPT-34", Page: "hr/reports/leave-absent"),
        ]),
        new(12, "ปิดงวดค่าแรง", 1,
        [
            new("ปิดงวดค่าแรงตามปกติ", SubMenu: 6),
            new("ปิดงวดค่าแรงเป็น 2 ช่วง", SubMenu: 13),
            new("วิธีการทำเงินเดือนส่งแบงค์ทหารไทย", Code: "RPT-06-TTB", Page: "hr/pay-periods/bank-guide"),
            new("วิธีการทำเงิน OT ส่งแบงค์กสิกรไทย", Code: "RPT-06-KBANK", Page: "hr/pay-periods/bank-guide"),
        ]),
        new(6, "ปิดงวดค่าแรงตามปกติ", 12,
        [
            new("พิมพ์เวลาทำงาน", Code: "SCR-40", Page: "hr/pay-periods"),
            new("พิมพ์ค่าแรง", Code: "SCR-41", Page: "hr/pay-periods?step=3"),
            new("พิมพ์สรุปค่าแรง", SubMenu: 9),
            new("พิมพ์ค่าแรงส่งแบงค์", Code: "SCR-42", Page: "hr/pay-periods?step=5"),
            new("พิมพ์ SLIP", Code: "RPT-04", Page: "hr/pay-periods?step=6"),
            new("พิมพ์ค่าแรงสิ้นเดือนและสรุป", Code: "SCR-43", Page: "hr/reports/pay/month-end"),
            new("คำนวณโบนัสและปรับค่าแรง", SubMenu: 10),
            new("กองทุนสงเคราะห์ลูกจ้าง", Code: "SCR-43-WELFARE", Page: "hr/welfare-fund", IsNew: true), // not in the legacy: UAT 8, moved out of SCR-43; sits where the user drew it, after คำนวณโบนัส
        ]),
        new(9, "พิมพ์สรุปค่าแรง", 6,
        [
            new("ค่าแรงทั่วไป", Code: "RPT-03", Page: "hr/pay-periods?step=4"),
            new("ค่าแรงงานรับจ้าง", Code: "SCR-44", Page: "hr/pay/contract-labor"),
            new("สรุปค่าแรงแต่ละเดือน", Code: "RPT-09", Page: "hr/reports/pay/monthly"),
            new("รวมค่าแรง", Code: "RPT-10", Page: "hr/reports/pay/totals"),
        ]),
        new(10, "คำนวณโบนัสและพักร้อน", 6,
        [
            new("คำนวณโบนัส", Code: "SCR-50", Page: "hr/bonus"),
            new("คำนวณพักร้อน", Code: "SCR-51", Page: "hr/vacation-pay"),
            new("ปรับค่าแรง", Code: "SCR-52", Page: "hr/pay-adjustment"),
            new("พิมพ์ค่าแรงรวมโบนัสส่งแบงค์ (ทหารไทย)", Code: "RPT-40", Page: "hr/bonus"),
            new("พิมพ์เงิน OT รวมโบนัสส่งแบงค์ (กสิกร)", Code: "RPT-41", Page: "hr/bonus"),
            new("พิมพ์ SLIP รวมโบนัส", Code: "RPT-42", Page: "hr/bonus"),
        ]),
        new(13, "ปิดงวดค่าแรงเป็น 2 ช่วง", 12,
        [
            new("ปิดงวดค่าแรงช่วงที่ 1 (27–31 ธันวาคม ของทุกปี)", SubMenu: 14),
            new("ปิดงวดค่าแรงช่วงที่ 2 (1–11 มกราคม ของทุกปี)", SubMenu: 15),
        ]),
        new(14, "ปิดงวดค่าแรงช่วงที่ 1", 13,
        [
            new("พิมพ์เวลาทำงานช่วงที่ 1", Code: "SCR-40-1", Page: "hr/pay-periods/two-parts/1"),
            new("พิมพ์ค่าแรงช่วงที่ 1", Code: "SCR-45", Page: "hr/pay-periods/two-parts/1"),
            new("พิมพ์สรุปค่าแรงช่วงที่ 1", Code: "RPT-11-1", Page: "hr/pay-periods/two-parts/1"),
            new("พิมพ์ SLIP ช่วงที่ 1", Code: "RPT-04-1", Page: "hr/pay-periods/two-parts/1"),
        ]),
        new(15, "ปิดงวดค่าแรงช่วงที่ 2", 13,
        [
            new("พิมพ์เวลาทำงานช่วงที่ 2", Code: "SCR-40-2", Page: "hr/pay-periods/two-parts/2"),
            new("พิมพ์ค่าแรงช่วงที่ 2", Code: "SCR-46", Page: "hr/pay-periods/two-parts/2"),
            new("พิมพ์สรุปค่าแรงช่วงที่ 2", Code: "RPT-11-2", Page: "hr/pay-periods/two-parts/2"),
            new("พิมพ์ SLIP ช่วงที่ 2", Code: "RPT-04-2", Page: "hr/pay-periods/two-parts/2"),
            new("พิมพ์ค่าแรงส่งแบงค์ทั้ง 2 ช่วง", Code: "SCR-47", Page: "hr/pay-periods/two-parts/2"),
            new("พิมพ์สรุปค่าแรงทั้ง 2 ช่วง", Code: "RPT-11-12", Page: "hr/pay-periods/two-parts/2"),
        ]),
        new(11, "ประเมินผล", 1,
        [
            new("บันทึกการประเมินผล", Code: "SCR-53", Page: "hr/evaluations"),
            new("ประเมินผลประจำปี", Code: "SCR-54", Page: "hr/yearly-evaluation"),
        ]),
        new(18, "พิมพ์ใบลาและใบลาออก", 1,
        [
            new("พิมพ์ใบลา", Code: "RPT-50", Page: "hr/leave-form"),
            new("พิมพ์ใบลาออกและรายงาน", Code: "SCR-33", Page: "hr/resignation"),
            new("สรุปใบลาออกรายเดือน", Code: "RPT-55-sum", Page: "hr/reports/resignation-summary"),
            new("พิมพ์ทะเบียนผู้ประกันตน", Code: "RPT-51", Page: "reports/hr/insured-persons", NewTab: true),
            new("พิมพ์ทะเบียนผู้ประกันตนเฉพาะพนักงานที่มีอยู่ปัจจุบัน", Code: "RPT-51-current", Page: "reports/hr/insured-persons?current=true", NewTab: true),
            new("ประกาศการคำนวณพักร้อนพนักงานใหม่", Code: "RPT-52", Page: "reports/hr/vacation-notice", NewTab: true),
        ]),
        new(19, "พิมพ์หนังสือรับรอง", 2,
        [
            new("พิมพ์หนังสือรับรอง", Code: "RPT-53", Page: "hr/certificates"),
            new("พิมพ์หนังสือเกษียณหรือปลดออก", Code: "RPT-54", Page: "hr/severance"),
        ]),
    ]);
}
