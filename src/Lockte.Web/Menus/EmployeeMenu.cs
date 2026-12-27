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
            new("ข้อมูลพนักงาน", SubMenu: 2, Hint: "ทะเบียนพนักงาน สัญญา และหนังสือต่างๆ"),
            new("เวลาทำงาน", SubMenu: 7, Hint: "วันหยุด บันทึกเวลาทำงาน และ OT"),
            new("การลางานและใบเตือน", SubMenu: 4, Hint: "การลา ใบเตือน และสิทธิ์วันลา"),
            new("ปิดงวดค่าแรง", SubMenu: 12, Hint: "คิดค่าแรงและพิมพ์เอกสารของงวด"),
            new("พิมพ์ใบลางาน, ใบลาออกและทะเบียนผู้ประกันสังคม", SubMenu: 18, Hint: "ใบลา ใบลาออก และทะเบียนผู้ประกันตน"),
            new("การประเมินผลพนักงาน", SubMenu: 11, Hint: "ประเมินผลพนักงาน"),
            // เลขเอกสารควบคุม (#52) is no longer a menu item (UAT-6, #282): the legacy had none; the page /document-numbers stays by its URL.
        ]),
        new(2, "ข้อมูลพนักงาน", 1,
        [
            new("เพิ่มข้อมูลพนักงาน", Code: "SCR-02", Page: "hr/employees/new", Hint: "ลงทะเบียนพนักงานใหม่"),
            new("แก้ไขข้อมูลพนักงาน", Code: "SCR-03", Page: "hr/employees", Hint: "ค้นหาและแก้ไขข้อมูลพนักงาน"),
            new("พนักงานยังไม่ผ่านทดลองงาน", Code: "RPT-20", Page: "reports/hr/employees/on-probation", NewTab: true, Hint: "รายชื่อที่ยังอยู่ในช่วงทดลองงาน"),
            new("พิมพ์รายชื่อพนักงาน", Code: "SCR-04", Page: "hr/employees/lists", Hint: "พิมพ์รายชื่อพนักงานแบบต่างๆ"),
            new("เพิ่มและแก้ไขรายชื่อแผนก", Code: "SCR-05", Page: "org/departments", Hint: "เพิ่มหรือแก้ไขชื่อแผนก"),
            new("พิมพ์หนังสือรับรอง, เกษียณและปลดออก", SubMenu: 19, Hint: "หนังสือรับรอง เกษียณ และปลดออก"),
            new("พิมพ์ใบอนุมัติผ่านทดลองงาน", Code: "SCR-06", Page: "hr/employees/probation-approval", Hint: "ใบอนุมัติให้ผ่านทดลองงาน"),
            // #399: the print buttons of the legacy EMPLO form as menu items: pick an employee, then print (ViewPay, ADR 0004).
            new("พิมพ์แบบ คร.2", Code: "RPT-57", Page: "hr/employees/print/kor2", Hint: "เลือกพนักงานแล้วพิมพ์แบบ คร.2"),
            new("พิมพ์สัญญาจ้างรายวัน", Code: "RPT-56-daily", Page: "hr/employees/print/daily", Hint: "เลือกพนักงานแล้วพิมพ์สัญญาจ้างรายวัน"),
            new("พิมพ์สัญญาจ้างรายเดือน", Code: "RPT-56-monthly", Page: "hr/employees/print/monthly", Hint: "เลือกพนักงานแล้วพิมพ์สัญญาจ้างรายเดือน"),
            new("พิมพ์ฟอร์มการรับพนักงาน", Code: "RPT-56-hiring", Page: "hr/employees/print/hiring", Hint: "เลือกพนักงานแล้วพิมพ์ฟอร์มรับเข้าทำงาน"),
        ]),
        new(7, "วันอาทิตย์และวันหยุด", 1,
        [
            new("บันทึกการทำงาน", SubMenu: 3, Hint: "บันทึกการมาทำงานและรายงานเวลา"),
            new("พิมพ์ใบขออนุมัติทำล่วงเวลา", Code: "SCR-14", Page: "hr/time/overtime-sheet", Hint: "ใบขออนุมัติทำงานล่วงเวลา"),
            new("เพิ่มและแก้ไขวันอาทิตย์", Code: "SCR-15", Page: "hr/calendar/weekly", Hint: "กำหนดวันอาทิตย์ของปฏิทินทำงาน"),
            new("เพิ่มและแก้ไขวันหยุด", Code: "SCR-16", Page: "hr/calendar/holidays", Hint: "กำหนดวันหยุด"),
            new("รายงานทำล่วงเวลาจริง", Code: "RPT-14", Page: "hr/reports/overtime", Hint: "ชั่วโมง OT ที่ทำจริง"),
            new("รายงานการมาทำงาน", Code: "RPT-15", Page: "hr/reports/attendance", Hint: "สรุปการมาทำงาน"),
        ]),
        new(3, "เวลาทำงาน", 7,
        [
            new("บันทึก, แก้ไขและพิมพ์รายงานพนักงานไม่มาทำงาน", Code: "SCR-10", Page: "hr/time/absences", Hint: "บันทึกคนที่ไม่มา และพิมพ์รายงาน"),
            new("บันทึกเวลาทำงานให้ทุกคน", Code: "SCR-11", Page: "hr/time/normal", Hint: "สร้างเวลาปกติของวันให้ทุกคน กดซ้ำจะได้รายการซ้ำ"),
            new("บันทึกเวลาทำงาน, OT, วันอาทิตย์และวันหยุด", Code: "SCR-12", Page: "hr/time/entry", Hint: "คีย์เวลาทำงาน OT และวันหยุด"),
            new("แก้ไขและลบเวลาทำงาน", Code: "SCR-13", Page: "hr/time/edit", Hint: "แก้หรือลบเวลาที่บันทึกแล้ว"),
            new("รายงานพนักงานที่มาทำงานสาย", Code: "RPT-12", Page: "hr/reports/late", Hint: "รายชื่อคนมาสาย"),
            new("รายงานสรุปชั่วโมงทำงาน", Code: "RPT-13", Page: "hr/reports/work-hours", Hint: "ชั่วโมงทำงานรวม"),
            new("บันทึกและพิมพ์รายงานพนักงานสแกนนิ้วไม่ติดหรือไม่ได้สแกนนิ้ว", Code: "SCR-10-SCAN", Page: "hr/time/missed-scans", IsNew: true, Hint: "บันทึกคนที่ไม่มีข้อมูลสแกนนิ้ว"), // แก้ครั้งที่ 18, not in the legacy
        ]),
        new(4, "การลางานและใบเตือน", 1,
        [
            new("บันทึกและแก้ไขการลางาน", Code: "SCR-30", Page: "hr/leave", Hint: "คีย์และแก้ใบลา"),
            new("พิมพ์รายงานการลางาน", SubMenu: 17, Hint: "รายงานการลาแบบต่างๆ"),
            new("ลบข้อมูลการลางาน", Code: "SCR-31", Page: "hr/leave/delete", Hint: "ลบใบลาตามช่วงวันที่"),
            new("ย้ายข้อมูลการลางาน", Code: "SCR-60-leave", Page: "hr/leave/move", Hint: "ซ่อนใบลาเก่าจากหน้าแก้ไข รายงานยังนับอยู่"),
            new("บันทึกและแก้ไขใบเตือน", Code: "SCR-32", Page: "hr/warnings", Hint: "คีย์และแก้ใบเตือน"),
            new("พิมพ์รายงานใบเตือน", Code: "RPT-30", Page: "hr/reports/warnings", Hint: "รายงานใบเตือน"),
            new("ย้ายข้อมูลใบเตือน", Code: "SCR-60-warnings", Page: "hr/warnings/move", Hint: "ซ่อนใบเตือนเก่าจากหน้าแก้ไข รายงานยังนับอยู่"),
            new("ตั้งค่าสิทธิ์วันลา", Code: "SETTINGS-LEAVE", Page: "hr/leave-entitlements", IsNew: true, Hint: "กำหนดจำนวนวันลาตามช่วงวันที่"),
        ]),
        new(17, "พิมพ์รายงานการลางาน", 4,
        [
            new("พิมพ์ลางานทั้งแผนก", Code: "RPT-31", Page: "hr/reports/leave-department", Hint: "การลาของทั้งแผนก"),
            new("พิมพ์ลางานรายบุคคล", Code: "RPT-32", Page: "hr/reports/leave-employee", Hint: "การลาของพนักงานคนเดียว"),
            new("พิมพ์สรุปการลางาน", Code: "RPT-33", Page: "hr/reports/leave-summary", Hint: "สรุปจำนวนวันลา"),
            new("พิมพ์พนักงานขาดงาน", Code: "RPT-34", Page: "hr/reports/leave-absent", Hint: "รายชื่อคนขาดงาน"),
        ]),
        new(12, "ปิดงวดค่าแรง", 1,
        [
            new("ปิดงวดค่าแรงตามปกติ", SubMenu: 6, Hint: "งวดปกติ ตั้งแต่เวลาทำงานจนถึง SLIP"),
            new("ปิดงวดค่าแรงเป็น 2 ช่วง", SubMenu: 13, Hint: "งวดปีใหม่ที่แยกคิดสองช่วง"),
            new("วิธีการทำเงินเดือนส่งแบงค์ทหารไทย", Code: "RPT-06-TTB", Page: "hr/pay-periods/bank-guide", Hint: "ขั้นตอนส่งไฟล์เงินเดือนให้ธนาคาร"),
            new("วิธีการทำเงิน OT ส่งแบงค์กสิกรไทย", Code: "RPT-06-KBANK", Page: "hr/pay-periods/bank-guide", Hint: "ขั้นตอนส่งไฟล์ OT ให้ธนาคาร"),
        ]),
        new(6, "ปิดงวดค่าแรงตามปกติ", 12,
        [
            new("พิมพ์เวลาทำงาน", Code: "SCR-40", Page: "hr/pay-periods", Hint: "ขั้นแรกของงวด ตรวจและพิมพ์เวลาทำงาน"),
            new("พิมพ์ค่าแรง", Code: "SCR-41", Page: "hr/pay-periods?step=3", Hint: "คิดและพิมพ์ค่าแรงของงวด"),
            new("พิมพ์สรุปค่าแรง", SubMenu: 9, Hint: "รายงานสรุปค่าแรง"),
            new("พิมพ์ค่าแรงส่งแบงค์", Code: "SCR-42", Page: "hr/pay-periods?step=5", Hint: "ยอดค่าแรงสำหรับส่งธนาคาร"),
            new("พิมพ์ SLIP", Code: "RPT-04", Page: "hr/pay-periods?step=6", Hint: "ใบจ่ายค่าแรงรายคน"),
            new("พิมพ์ค่าแรงสิ้นเดือนและสรุป", Code: "SCR-43", Page: "hr/reports/pay/month-end", Hint: "ค่าแรงสิ้นเดือนและใบสรุป"),
            new("คำนวณโบนัสและปรับค่าแรง", SubMenu: 10, Hint: "โบนัส พักร้อน และปรับค่าแรง"),
            new("กองทุนสงเคราะห์ลูกจ้าง", Code: "SCR-43-WELFARE", Page: "hr/welfare-fund", IsNew: true, Hint: "ยอดเงินส่งกองทุน และอัตราสมทบ"), // not in the legacy: UAT 8, moved out of SCR-43; sits where the user drew it, after คำนวณโบนัส
        ]),
        new(9, "พิมพ์สรุปค่าแรง", 6,
        [
            new("ค่าแรงทั่วไป", Code: "RPT-03", Page: "hr/pay-periods?step=4", Hint: "สรุปค่าแรงของงวด"),
            new("ค่าแรงงานรับจ้าง", Code: "SCR-44", Page: "hr/pay/contract-labor", Hint: "ค่าแรงของงานรับจ้าง ตามช่วงวันที่และลูกค้า"),
            new("สรุปค่าแรงแต่ละเดือน", Code: "RPT-09", Page: "hr/reports/pay/monthly", Hint: "ค่าแรงรวมรายเดือน"),
            new("รวมค่าแรง", Code: "RPT-10", Page: "hr/reports/pay/totals", Hint: "ค่าแรงรวมทั้งช่วง"),
        ]),
        new(10, "คำนวณโบนัสและพักร้อน", 6,
        [
            new("คำนวณโบนัส", Code: "SCR-50", Page: "hr/bonus", Hint: "คิดโบนัสของพนักงาน"),
            new("คำนวณพักร้อน", Code: "SCR-51", Page: "hr/vacation-pay", Hint: "คิดเงินพักร้อน"),
            new("ปรับค่าแรง", Code: "SCR-52", Page: "hr/pay-adjustment", Hint: "ปรับอัตราค่าแรง"),
            new("พิมพ์ค่าแรงรวมโบนัสส่งแบงค์ (ทหารไทย)", Code: "RPT-40", Page: "hr/bonus", Hint: "ยอดค่าแรงรวมโบนัส ส่งธนาคารทหารไทย"),
            new("พิมพ์เงิน OT รวมโบนัสส่งแบงค์ (กสิกร)", Code: "RPT-41", Page: "hr/bonus", Hint: "ยอด OT รวมโบนัส ส่งธนาคารกสิกร"),
            new("พิมพ์ SLIP รวมโบนัส", Code: "RPT-42", Page: "hr/bonus", Hint: "ใบจ่ายที่รวมโบนัส"),
        ]),
        new(13, "ปิดงวดค่าแรงเป็น 2 ช่วง", 12,
        [
            new("ปิดงวดค่าแรงช่วงที่ 1 (27–31 ธันวาคม ของทุกปี)", SubMenu: 14, Hint: "ค่าแรงของวันที่ 27–31 ธันวาคม"),
            new("ปิดงวดค่าแรงช่วงที่ 2 (1–11 มกราคม ของทุกปี)", SubMenu: 15, Hint: "ค่าแรงของวันที่ 1–11 มกราคม"),
        ]),
        new(14, "ปิดงวดค่าแรงช่วงที่ 1", 13,
        [
            new("พิมพ์เวลาทำงานช่วงที่ 1", Code: "SCR-40-1", Page: "hr/pay-periods/two-parts/1", Hint: "เวลาทำงานของช่วงแรก"),
            new("พิมพ์ค่าแรงช่วงที่ 1", Code: "SCR-45", Page: "hr/pay-periods/two-parts/1", Hint: "คิดค่าแรงช่วงแรก"),
            new("พิมพ์สรุปค่าแรงช่วงที่ 1", Code: "RPT-11-1", Page: "hr/pay-periods/two-parts/1", Hint: "สรุปค่าแรงช่วงแรก"),
            new("พิมพ์ SLIP ช่วงที่ 1", Code: "RPT-04-1", Page: "hr/pay-periods/two-parts/1", Hint: "ใบจ่ายค่าแรงช่วงแรก"),
        ]),
        new(15, "ปิดงวดค่าแรงช่วงที่ 2", 13,
        [
            new("พิมพ์เวลาทำงานช่วงที่ 2", Code: "SCR-40-2", Page: "hr/pay-periods/two-parts/2", Hint: "เวลาทำงานของช่วงที่สอง"),
            new("พิมพ์ค่าแรงช่วงที่ 2", Code: "SCR-46", Page: "hr/pay-periods/two-parts/2", Hint: "คิดค่าแรงช่วงที่สอง"),
            new("พิมพ์สรุปค่าแรงช่วงที่ 2", Code: "RPT-11-2", Page: "hr/pay-periods/two-parts/2", Hint: "สรุปค่าแรงช่วงที่สอง"),
            new("พิมพ์ SLIP ช่วงที่ 2", Code: "RPT-04-2", Page: "hr/pay-periods/two-parts/2", Hint: "ใบจ่ายค่าแรงช่วงที่สอง"),
            new("พิมพ์ค่าแรงส่งแบงค์ทั้ง 2 ช่วง", Code: "SCR-47", Page: "hr/pay-periods/two-parts/2", Hint: "รวมยอดสองช่วงสำหรับส่งธนาคาร"),
            new("พิมพ์สรุปค่าแรงทั้ง 2 ช่วง", Code: "RPT-11-12", Page: "hr/pay-periods/two-parts/2", Hint: "สรุปค่าแรงรวมสองช่วง"),
        ]),
        new(11, "ประเมินผล", 1,
        [
            new("บันทึกการประเมินผล", Code: "SCR-53", Page: "hr/evaluations", Hint: "คีย์ผลประเมินรายคน"),
            new("ประเมินผลประจำปี", Code: "SCR-54", Page: "hr/yearly-evaluation", Hint: "สรุปผลประเมินประจำปี"),
        ]),
        new(18, "พิมพ์ใบลาและใบลาออก", 1,
        [
            new("พิมพ์ใบลา", Code: "RPT-50", Page: "hr/leave-form", Hint: "พิมพ์แบบใบลา"),
            new("พิมพ์ใบลาออกและรายงาน", Code: "SCR-33", Page: "hr/resignation", Hint: "บันทึกการลาออกและพิมพ์ใบลาออก"),
            new("สรุปใบลาออกรายเดือน", Code: "RPT-55-sum", Page: "hr/reports/resignation-summary", Hint: "จำนวนคนลาออกแต่ละเดือน"),
            new("พิมพ์ทะเบียนผู้ประกันตน", Code: "RPT-51", Page: "reports/hr/insured-persons", NewTab: true, Hint: "ทะเบียนผู้ประกันตนทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์ทะเบียนผู้ประกันตนเฉพาะพนักงานที่มีอยู่ปัจจุบัน", Code: "RPT-51-current", Page: "reports/hr/insured-persons?current=true", NewTab: true, Hint: "เฉพาะพนักงานปัจจุบัน (เปิดเป็น PDF)"),
            new("ประกาศการคำนวณพักร้อนพนักงานใหม่", Code: "RPT-52", Page: "reports/hr/vacation-notice", NewTab: true, Hint: "ประกาศวิธีคิดพักร้อนของพนักงานใหม่ (เปิดเป็น PDF)"),
        ]),
        new(19, "พิมพ์หนังสือรับรอง", 2,
        [
            new("พิมพ์หนังสือรับรอง", Code: "RPT-53", Page: "hr/certificates", Hint: "หนังสือรับรองของพนักงาน"),
            new("พิมพ์หนังสือเกษียณหรือปลดออก", Code: "RPT-54", Page: "hr/severance", Hint: "หนังสือเกษียณอายุหรือปลดออก"),
        ]),
    ]);
}
