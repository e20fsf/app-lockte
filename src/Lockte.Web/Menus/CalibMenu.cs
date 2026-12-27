using MudBlazor;
namespace Lockte.Web.Menus;

/// <summary>
/// โครงเมนูเดิมของ <c>สอบเทียบ.accdb</c> (Switchboard) ตาม <c>specs/สอบเทียบ/screens.md</c> "แผนผังเมนู" (SCR-01) — same pages, order and
/// "กลับเมนูเดิม" targets (ภายนอก/ภายใน → เมนูหลัก, each type → ภายใน). Page numbers are the legacy Switchboard numbers
/// (หลัก 1, ภายนอก 2, ภายใน 3, เวอร์เนีย 4, เพรสเซอร์เกจ 5, เครื่องชั่ง 6, JIG 7, ตัวควบคุมอุณหภูมิ 8). Left out as decided in #191/#192:
/// จบโปรแกรม. The two labels the legacy misspelt ("สอบเทียบภานใน", "สอบเทียบภานนอก") are spelt right here.
/// Items that share one SCR/RPT across the six types carry the type as a suffix on their code. Every item is a placeholder until
/// the ticket that builds its screen sets <c>Page</c>.
/// </summary>
public static class CalibMenu
{
    public static string HrefOf(int number) => Menu.HrefOf(number);

    // The legacy Switchboard numbers of the menu pages.
    public const int External = 2;
    public const int Internal = 3;
    public const int Caliper = 4;
    public const int PressureGauge = 5;
    public const int Scale = 6;
    public const int Jig = 7;
    public const int TempControl = 8;

    public static ProgramMenu Menu { get; } = new("calib", "สอบเทียบ", Icons.Material.Filled.Straighten, "calib", "calib/menu", "calib",
    [
        new(1, "เมนูหลัก", null,
        [
            new("แผนการสอบเทียบ", Code: "RPT-01", Page: "reports/calib/plan", NewTab: true, Hint: "พิมพ์แผนสอบเทียบ (เปิดเป็น PDF)"),
            new("สอบเทียบภายนอก", SubMenu: External, Hint: "เครื่องมือที่ส่งบริษัทภายนอกสอบเทียบ"), // สอบเทียบภานนอก (สะกดตามต้นฉบับ)
            new("สอบเทียบภายใน", SubMenu: Internal, Hint: "เครื่องมือที่สอบเทียบเองในโรงงาน"), // สอบเทียบภานใน (สะกดตามต้นฉบับ)
            new("ตั้งค่าสอบเทียบ", Code: "SETTINGS", Page: "calib/settings", IsNew: true, Hint: "ข้อความ จำนวนเดือน และขนาดสติกเกอร์ที่ใช้ในรายงาน"), // not in the legacy: the fixed texts, months and sticker size it had in its reports (#202)
        ]),
        new(External, "สอบเทียบภายนอก", 1,
        [
            new("เพิ่มเครื่องมือวัด", Code: "SCR-02-ext", Page: "calib/instruments/ext/new", Hint: "ลงทะเบียนเครื่องมือใหม่"),
            new("แก้ไขและลบเครื่องมือวัด", Code: "SCR-03-ext", Page: "calib/instruments/ext", Hint: "ค้นหา แก้ไข หรือลบทะเบียน"),
            new("บัญชีรายชื่อเครื่องมือวัด", Code: "RPT-02-ext", Page: "reports/calib/register/ext", NewTab: true, Hint: "พิมพ์รายชื่อทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์ฟอร์มบันทึกผลการสอบเทียบ", Code: "RPT-03-ext", Page: "reports/calib/record/ext", NewTab: true, Hint: "พิมพ์ใบบันทึกผลการสอบเทียบ (เปิดเป็น PDF)"),
            new("เพิ่มรายชื่อบริษัทที่สอบเทียบ", Code: "SCR-06", Page: "calib/providers", Hint: "ลงทะเบียนบริษัทที่รับสอบเทียบ"),
        ]),
        new(Internal, "สอบเทียบภายใน", 1,
        [
            new("เวอร์เนีย, ไฮเกจ, ไมโครมิเตอร์", SubMenu: Caliper, Hint: "ทะเบียน ใบบันทึกผล และสติกเกอร์"),
            new("เพรสเซอร์เกจ", SubMenu: PressureGauge, Hint: "ทะเบียน ใบบันทึกผล และสติกเกอร์"),
            new("เครื่องชั่ง", SubMenu: Scale, Hint: "ทะเบียน ใบบันทึกผล และสติกเกอร์"),
            new("JIG", SubMenu: Jig, Hint: "ทะเบียน ใบตรวจสอบ และสติกเกอร์ JIG"),
            new("ตัวควบคุมอุณหภูมิ (TEMP CONTROL)", SubMenu: TempControl, Hint: "ทะเบียน ใบบันทึกผล และสติกเกอร์"),
        ]),
        new(Caliper, "เวอร์เนีย, ไฮเกจ, ไมโครมิเตอร์", Internal,
        [
            new("เพิ่มรายชื่อเครื่องมือวัด", Code: "SCR-02-caliper", Page: "calib/instruments/caliper/new", Hint: "ลงทะเบียนเครื่องมือใหม่"),
            new("แก้ไขและลบเครื่องมือวัด", Code: "SCR-03-caliper", Page: "calib/instruments/caliper", Hint: "ค้นหา แก้ไข หรือลบทะเบียน"),
            new("บัญชีรายชื่อเครื่องมือวัด", Code: "RPT-02-caliper", Page: "reports/calib/register/caliper", NewTab: true, Hint: "พิมพ์รายชื่อทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์บันทึกผลการสอบเทียบ", Code: "RPT-03-caliper", Page: "reports/calib/record/caliper", NewTab: true, Hint: "พิมพ์ใบบันทึกผลการสอบเทียบ (เปิดเป็น PDF)"),
            new("พิมพ์สติกเกอร์", Code: "SCR-04-caliper", Page: "calib/stickers/caliper", Hint: "พิมพ์สติกเกอร์ติดเครื่องมือ"),
        ]),
        new(PressureGauge, "เพรสเซอร์เกจ", Internal,
        [
            new("เพิ่มรายชื่อเครื่องมือวัด", Code: "SCR-02-pg", Page: "calib/instruments/pg/new", Hint: "ลงทะเบียนเครื่องมือใหม่"),
            new("แก้ไขและลบรายชื่อเครื่องมือวัด", Code: "SCR-03-pg", Page: "calib/instruments/pg", Hint: "ค้นหา แก้ไข หรือลบทะเบียน"),
            new("บัญชีรายชื่อเครื่องมือวัด", Code: "RPT-02-pg", Page: "reports/calib/register/pg", NewTab: true, Hint: "พิมพ์รายชื่อทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์บันทึกการสอบเทียบ", Code: "RPT-03-pg", Page: "reports/calib/record/pg", NewTab: true, Hint: "พิมพ์ใบบันทึกผลการสอบเทียบ (เปิดเป็น PDF)"),
            new("พิมพ์สติกเกอร์", Code: "SCR-04-pg", Page: "calib/stickers/pg", Hint: "พิมพ์สติกเกอร์ติดเครื่องมือ"),
        ]),
        new(Scale, "เครื่องชั่ง", Internal,
        [
            new("เพิ่มรายชื่อเครื่องชั่ง", Code: "SCR-02-scale", Page: "calib/instruments/scale/new", Hint: "ลงทะเบียนเครื่องมือใหม่"),
            new("แก้ไขและลบรายชื่อเครื่องชั่ง", Code: "SCR-03-scale", Page: "calib/instruments/scale", Hint: "ค้นหา แก้ไข หรือลบทะเบียน"),
            new("บัญชีรายชื่อเครื่องชั่ง", Code: "RPT-02-scale", Page: "reports/calib/register/scale", NewTab: true, Hint: "พิมพ์รายชื่อทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์บันทึกผลการสอบเทียบ", Code: "RPT-03-scale", Page: "reports/calib/record/scale", NewTab: true, Hint: "พิมพ์ใบบันทึกผลการสอบเทียบ (เปิดเป็น PDF)"),
            new("พิมพ์สติกเกอร์", Code: "SCR-04-scale", Page: "calib/stickers/scale", Hint: "พิมพ์สติกเกอร์ติดเครื่องมือ"),
        ]),
        new(Jig, "JIG", Internal,
        [
            new("เพิ่มรายชื่อ JIG", Code: "SCR-02-jig", Page: "calib/instruments/jig/new", Hint: "ลงทะเบียน JIG ใหม่"),
            new("แก้ไขและลบรายชื่อ JIG", Code: "SCR-03-jig", Page: "calib/instruments/jig", Hint: "ค้นหา แก้ไข หรือลบทะเบียน"),
            new("บัญชีรายชื่อ JIG", Code: "RPT-02-jig", Page: "reports/calib/register/jig", NewTab: true, Hint: "พิมพ์รายชื่อทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์บันทึกการตรวจสอบ JIG", Code: "SCR-05", Page: "calib/jig-print", Hint: "กดปุ่มรุ่นเพื่อพิมพ์ใบตรวจ JIG"),
            new("พิมพ์สติกเกอร์", Code: "SCR-04-jig", Page: "calib/stickers/jig", Hint: "พิมพ์สติกเกอร์ติดเครื่องมือ"),
            new("แก้ไขแบบตรวจ JIG", Code: "JIG-SHEETS", Page: "calib/jig-sheets", IsNew: true, Hint: "ตั้งค่าที่พิมพ์ในใบตรวจ JIG"), // not in the legacy: the values its 42 reports had typed in (#199)
        ]),
        new(TempControl, "ตัวควบคุมอุณหภูมิ (TEMP CONTROL)", Internal,
        [
            new("เพิ่มรายชื่อตัวควบคุมอุณหภูมิ", Code: "SCR-02-tc", Page: "calib/instruments/tc/new", Hint: "ลงทะเบียนเครื่องมือใหม่"),
            new("แก้ไขและลบรายชื่อตัวควบคุมอุณหภูมิ", Code: "SCR-03-tc", Page: "calib/instruments/tc", Hint: "ค้นหา แก้ไข หรือลบทะเบียน"),
            new("บัญชีรายชื่อตัวควบคุมอุณหภูมิ", Code: "RPT-02-tc", Page: "reports/calib/register/tc", NewTab: true, Hint: "พิมพ์รายชื่อทั้งหมด (เปิดเป็น PDF)"),
            new("พิมพ์บันทึกการสอบเทียบ", Code: "RPT-03-tc", Page: "reports/calib/record/tc", NewTab: true, Hint: "พิมพ์ใบบันทึกผลการสอบเทียบ (เปิดเป็น PDF)"),
            new("พิมพ์สติกเกอร์", Code: "SCR-04-tc", Page: "calib/stickers/tc", Hint: "พิมพ์สติกเกอร์ติดเครื่องมือ"),
        ]),
    ]);
}
