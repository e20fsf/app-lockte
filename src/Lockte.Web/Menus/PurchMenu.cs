using MudBlazor;
namespace Lockte.Web.Menus;

/// <summary>
/// โครงเมนูเดิมของ <c>วัตถุดิบ.accdb</c> (Switchboard) ตาม <c>specs/วัตถุดิบ/screens.md</c> "แผนผังเมนู" — same pages, order and
/// "กลับเมนูเดิม" targets. Page numbers are the legacy Switchboard numbers (หลัก 1, ผู้ขาย 9, วัตถุดิบ 10, จัดซื้อ 3,
/// รับวัตถุดิบและรายงาน 8, รับวัตถุดิบ 5, รายงาน 2, บันทึก/ประเมิน 7, สต็อก 11). Labels use the <c>CONTEXT.md</c> terms where
/// the legacy ones are listed as _Avoid_ (STOCK → สต็อก, ค้างส่ง → ยอดค้างรับ); the legacy label is in the comment beside each
/// renamed one. Left out as decided in #211/#212: ลบข้อมูลปีที่แล้ว (SCR-19), จบโปรแกรม, and everything no menu item opens (Q-02).
/// Every item is a placeholder until the ticket that builds its screen sets <c>Page</c>.
/// </summary>
public static class PurchMenu
{
    public static string HrefOf(int number) => Menu.HrefOf(number);

    public static ProgramMenu Menu { get; } = new("purch", "วัตถุดิบ", Icons.Material.Filled.Inventory2, "purch", "purch/menu", "purch",
    [
        new(1, "เมนูหลัก", null,
        [
            new("ข้อมูลผู้ขาย", SubMenu: 9, Hint: "ทะเบียนผู้ขาย"), // ขัอมูลผู้ขาย (สะกดตามต้นฉบับ)
            new("ข้อมูลวัตถุดิบ", SubMenu: 10, Hint: "ทะเบียนวัตถุดิบ"),
            new("พิมพ์ใบขออนุมัติสั่งซื้อและใบสั่งซื้อ", SubMenu: 3, Hint: "ใบขออนุมัติ ใบสั่งซื้อ และแผนก"),
            new("รับวัตถุดิบและรายงาน", SubMenu: 8, Hint: "บันทึกของเข้าและรายงานการรับ"),
            new("สต็อกวัตถุดิบ", SubMenu: 11, Hint: "เบิก ตัดสต็อก และสต็อกการ์ด"), // STOCK วัตถุดิบ
            new("ตั้งค่าจัดซื้อ", Code: "SETTINGS", Page: "purch/settings", IsNew: true, Hint: "ค่าที่ใช้ในเอกสารจัดซื้อ"), // not in the legacy: the values it hard-coded (#212)
        ]),
        new(9, "ข้อมูลผู้ขาย", 1,
        [
            new("เพิ่มข้อมูลผู้ขาย", Code: "SCR-02-1", Page: "purch/suppliers/new", Hint: "ลงทะเบียนผู้ขายใหม่"), // เพิ่มขัอมูลผู้ขาย
            new("แก้ไข, พิมพ์รายชื่อผู้ขายและพิมพ์ความมุ่งมั่น", Code: "SCR-02-2", Page: "purch/suppliers", Hint: "ค้นหา แก้ไข และพิมพ์รายชื่อผู้ขาย"),
        ]),
        new(10, "ข้อมูลวัตถุดิบ", 1,
        [
            new("เพิ่มรายชื่อวัตถุดิบ", Code: "SCR-17-1", Page: "purch/materials/new", Hint: "ลงทะเบียนวัตถุดิบใหม่"),
            new("แก้ไขและพิมพ์รายชื่อวัตถุดิบ", Code: "SCR-17-2", Page: "purch/materials", Hint: "ค้นหา แก้ไข และพิมพ์รายชื่อวัตถุดิบ"),
        ]),
        new(3, "ใบขออนุมัติสั่งซื้อและใบสั่งซื้อ", 1,
        [
            new("พิมพ์ใบขออนุมัติสั่งซื้อ", Code: "SCR-03", Page: "purch/requests/new", Hint: "สร้างใบขออนุมัติใบใหม่"),
            new("เพิ่ม, แก้ไขและลบใบขออนุมัติสั่งซื้อ", Code: "SCR-06", Page: "purch/requests", Hint: "ค้นตามเลขที่ แก้ไข ลบ หรือพิมพ์ซ้ำ"),
            new("พิมพ์ใบสั่งซื้อ", Code: "SCR-05", Page: "purch/orders/new", Hint: "ออกใบสั่งซื้อจากใบขออนุมัติ"),
            new("แก้ไขและลบใบสั่งซื้อ", Code: "SCR-07", Page: "purch/orders", Hint: "ค้นตามเลขที่ แก้ไข ลบ หรือพิมพ์ซ้ำ"),
            new("เพิ่มหรือแก้ไขเลขที่ใบขออนุมัติสั่งซื้อ", Code: "SCR-08", Page: "purch/requests", Hint: "เปิดหน้าเดียวกับแก้ไขใบขออนุมัติ"),
            new("เพิ่มหรือแก้ไขเลขที่ใบสั่งซื้อ", Code: "SCR-09", Page: "purch/orders", Hint: "เปิดหน้าเดียวกับแก้ไขใบสั่งซื้อ"),
            new("เพิ่ม, แก้ไขและลบรายชื่อแผนก", Code: "SCR-10", Page: "purch/departments", Hint: "จัดการรายชื่อแผนก"),
        ]),
        new(8, "รับวัตถุดิบและรายงาน", 1,
        [
            new("รับวัตถุดิบ", SubMenu: 5, Hint: "บันทึกของที่รับเข้าและผลตรวจ"),
            new("รายงานการรับวัตถุดิบ", SubMenu: 2, Hint: "รายงานของเข้า ของค้างรับ และยอดซื้อ"),
            // ?from=8: the report pages of menu 2, the query keeps their breadcrumb on the report's own item (ProgramMenu.Trail)
            new("รับวัตถุดิบหลัก", Code: "SCR-20-1", Page: "purch/reports/receipts/summary?from=8", Hint: "สรุปการรับวัตถุดิบ พิมพ์เฉพาะวัตถุดิบหลักได้"),
            new("รับสินค้าซื้อมาขาย", Code: "SCR-20-2", Page: "purch/reports/receipts/resale?from=8", Hint: "รายงานการรับสินค้าซื้อมาขายไป"), // รับสินค้าซื้อมาขายไป
        ]),
        new(5, "รับวัตถุดิบ", 8,
        [
            new("จัดซื้อรับวัตถุดิบ", Code: "SCR-11", Page: "purch/receipts/new", Hint: "จัดซื้อคีย์ของที่รับเข้า"),
            new("แก้ไขและลบการรับวัตถุดิบ", Code: "SCR-12", Page: "purch/receipts", Hint: "แก้หรือลบรายการรับ"),
            new("QA รับวัตถุดิบ", Code: "SCR-13", Page: "purch/receipts/qa", Hint: "QA บันทึกการรับและผลตรวจ"),
        ]),
        new(2, "รายงานการรับวัตถุดิบ", 8,
        [
            new("ใบขออนุมัติสั่งซื้อที่ยังไม่ได้พิมพ์ใบสั่งซื้อ", Code: "RPT-03", Page: "reports/purch/backlog/requests", NewTab: true, Hint: "ใบขออนุมัติที่ยังรอออกใบสั่งซื้อ (เปิดเป็น PDF)"),
            new("รายงานวัตถุดิบที่ยังไม่ได้รับ", Code: "RPT-04", Page: "reports/purch/backlog/orders", NewTab: true, Hint: "สั่งแล้วแต่ยังไม่ได้รับของ (เปิดเป็น PDF)"), // ยอดค้างรับ
            new("พิมพ์บันทึกการรับวัตถุดิบ, แบบการประเมินผู้ขายและสรุป", SubMenu: 7, Hint: "แบบบันทึกการรับ และการประเมินผู้ขาย"),
            new("พิมพ์รายงานการรับวัตถุดิบแต่ละแผนก", Code: "RPT-12", Page: "purch/reports/receipts/department", Hint: "ของที่รับแยกตามแผนก"),
            new("พิมพ์รายงานการรับวัตถุดิบตามชื่อ", Code: "RPT-15", Page: "purch/reports/receipts/material", Hint: "ของที่รับแยกตามชื่อวัตถุดิบ"),
            new("พิมพ์รายงานการรับวัตถุดิบตามชื่อผู้ขาย", Code: "RPT-18", Page: "purch/reports/receipts/supplier", Hint: "ของที่รับแยกตามผู้ขาย"),
            new("พิมพ์สรุปการรับวัตถุดิบ", Code: "RPT-20", Page: "purch/reports/receipts/summary", Hint: "สรุปยอดรับ"), // RPT-23 หลักอยู่หน้าเดียวกัน
            new("พิมพ์สรุปการรับวัตถุดิบรายเดือนทั้งปี", Code: "RPT-21", Page: "purch/reports/receipts/yearly", Hint: "ยอดรับรายเดือนตลอดปี"), // RPT-24 หลักอยู่หน้าเดียวกัน
            new("พิมพ์รายงานการรับสินค้าซื้อมาขายไป", Code: "RPT-25", Page: "purch/reports/receipts/resale", Hint: "ของซื้อมาขายไปที่รับเข้า"),
            new("พิมพ์การซื้อวัตถุดิบรายปีตามชื่อ", Code: "RPT-16", Page: "purch/reports/receipts/yearly-materials", Hint: "ยอดซื้อรายปีของแต่ละวัตถุดิบ"), // RPT-17 จำนวนหน่วยอยู่หน้าเดียวกัน
            new("พิมพ์การซื้อวัตถุดิบแยกแผนก", Code: "RPT-22", Page: "purch/reports/receipts/department-purchases", Hint: "ยอดซื้อแยกตามแผนก"),
        ]),
        new(7, "บันทึกการรับวัตถุดิบ, แบบการประเมินผู้ขายและสรุป", 2,
        [
            new("พิมพ์บันทึกการรับของ", Code: "RPT-05", Page: "purch/reports/incoming/record", Hint: "แบบบันทึกการรับของ"),
            new("พิมพ์บันทึกการทำ INCOMING INSPECTION", Code: "RPT-06", Page: "purch/reports/incoming/inspection", Hint: "แบบตรวจรับวัตถุดิบ"),
            new("พิมพ์แบบผลการประเมินติดตามผู้ขายประจำไตรมาส", Code: "RPT-07", Page: "purch/reports/evaluation", Hint: "ผลประเมินผู้ขายรายไตรมาส"),
            new("พิมพ์แบบผลการประเมินผู้ขายประจำปี", Code: "RPT-08", Page: "purch/reports/evaluation-annual", Hint: "ผลประเมินผู้ขายรายปี"),
            new("พิมพ์สรุปการประเมินผู้ขาย", Code: "RPT-09", Page: "purch/reports/evaluation-summary", Hint: "สรุปผลประเมินทุกผู้ขาย"),
            new("พิมพ์บันทึกการส่งอลูมิเนียมไปหลอม", Code: "RPT-10", Hint: "ยังไม่เปิดใช้ในเว็บ"),
            new("พิมพ์ใบสั่งซื้อต่ำกว่า 5,000 บาท", Code: "RPT-11", Page: "purch/reports/receipts/small-orders", Hint: "ใบสั่งซื้อยอดต่ำกว่า 5,000 บาท"),
            new("พิมพ์สรุปจำนวนใบขออนุมัติสั่งซื้อรายเดือนแยกตามแผนก", Code: "REQ-MONTHLY", Page: "purch/reports/requests-monthly", IsNew: true, Hint: "จำนวนใบขออนุมัติของแต่ละแผนกต่อเดือน"), // not in the legacy: #420
        ]),
        new(11, "สต็อกวัตถุดิบ", 1, // STOCK วัตถุดิบ
        [
            new("เบิกและแก้ไขใบเบิกวัตถุดิบ", Code: "SCR-14", Page: "purch/stock/issue", Hint: "เบิกวัตถุดิบออกจากสต็อก"),
            new("พิมพ์สต็อกการ์ดวัตถุดิบ", Code: "RPT-14", Page: "purch/reports/stock/card", Hint: "รับเข้า เบิกออก และคงเหลือของวัตถุดิบ"), // STOCK CARD
            new("พิมพ์รายงานการตัดสต็อก", Code: "RPT-26", Page: "purch/reports/stock/cut", Hint: "รายงานยอดของการตัดสต็อก"),
            new("ตัดสต็อกวัตถุดิบ", Code: "SCR-18", Page: "purch/stock/close", Hint: "ปิดงวดสิ้นเดือน ยกยอดคงเหลือไปงวดใหม่"), // ตัด STOCK วัตถุดิบ
            new("แก้ไขหรือเพิ่มสต็อกวัตถุดิบ", Code: "SCR-16", Page: "purch/stock/entries", Hint: "แก้หรือเพิ่มรายการสต็อกด้วยมือ"), // แก้ไขหรือเพิ่ม STOCK วัตถุดิบ
        ]),
    ]);
}
