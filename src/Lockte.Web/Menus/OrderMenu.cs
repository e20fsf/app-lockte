using MudBlazor;
namespace Lockte.Web.Menus;

/// <summary>
/// โครงเมนูเดิมของ <c>ผลผลิตและORDER.accdb</c> (Switchboard) ตาม <c>specs/ผลผลิตและORDER/screens.md</c> "แผนผังเมนู" —
/// same pages, order and "กลับเมนูเดิม" targets, including oddities (เมนู 14 lists the departments in another order than
/// เมนู 12 and returns to เมนู 15). Labels use the <c>CONTEXT.md</c> terms where the legacy ones are listed as _Avoid_
/// (เซล → เขตการขาย, ส่งออก → การส่งของ, STOCK → สต็อกสินค้า, พิมพ์ → แม่พิมพ์, SALE ORDER → ORDER); the legacy label is in
/// the comment beside each renamed one. Left out as decided in #27/#102: ลบข้อมูลปีที่แล้ว (SCR-22), ย้ายข้อมูลผลผลิต
/// (BR-019), NCR (SCR-20), จบโปรแกรม, and everything no menu item opens.
/// </summary>
public static class OrderMenu
{
    public static string HrefOf(int number) => Menu.HrefOf(number);

    public static ProgramMenu Menu { get; } = new("order", "ผลผลิตและ ORDER", Icons.Material.Filled.Factory, "order", "order/menu", "order",
    [
        new(1, "เมนูหลัก", null,
        [
            new("ข้อมูลลูกค้า", SubMenu: 7, Hint: "ลงทะเบียนและแก้ไขร้านค้า"),
            new("ข้อมูลสินค้า", SubMenu: 8, Hint: "ลงทะเบียนและแก้ไขสินค้า"),
            new("ORDER ลูกค้าและเขตการขาย", SubMenu: 2, Hint: "รับคำสั่งซื้อ ติดตามค้างส่ง และการส่งของ"), // ORDERลูกค้าและเซล
            new("ผลผลิต", SubMenu: 3, Hint: "บันทึกการผลิตและดูแลสต็อกสินค้า"),
            new("แม่พิมพ์และรหัสเครื่องจักร", SubMenu: 6, Hint: "ทะเบียนแม่พิมพ์ เครื่องจักร และยอดใช้พิมพ์"),
            new("QA พิมพ์รายงานการตรวจสอบ", SubMenu: 15, Hint: "พิมพ์ใบตรวจสอบคุณภาพ"), // QAพิมพ์รายงานการตรวจสอบ
        ]),
        new(7, "ข้อมูลลูกค้า", 1,
        [
            new("เพิ่มข้อมูลลูกค้า", Code: "SCR-02-1", Page: "order/customers/new", Hint: "ลงทะเบียนร้านใหม่ เขตการขายตั้งจากรหัสลูกค้า"),
            new("แก้ไขและพิมพ์ข้อมูลลูกค้า", Code: "SCR-02-2", Page: "order/customers", Hint: "ค้นหา แก้ไข และพิมพ์รายชื่อลูกค้า"),
        ]),
        new(8, "ข้อมูลสินค้า", 1,
        [
            new("เพิ่มข้อมูลสินค้า", Code: "SCR-03-1", Page: "order/products/new", Hint: "ลงทะเบียนสินค้าใหม่"),
            new("แก้ไขและพิมพ์ข้อมูลสินค้า", Code: "SCR-03-2", Page: "order/products", Hint: "ค้นหา แก้ไข และพิมพ์รายการสินค้า"),
        ]),
        new(2, "ORDER", 1,
        [
            new("รับ ORDER และพิมพ์สรุปการรับ", SubMenu: 17, Hint: "เปิดใบ ORDER ใหม่และดูสรุปการรับ"),
            new("แก้ไข, ลบ ORDER และเขตการขาย", SubMenu: 9, Hint: "แก้ไขหรือลบใบที่รับแล้ว และเขตการขาย"), // แก้ไข,ลบ ORDERและเซล
            new("ยอดค้างส่ง", SubMenu: 13, Hint: "รายงานว่ายังต้องส่งอะไร"), // ORDER ค้างส่ง
            new("กำหนดส่ง (พิมพ์รายงานให้สโตร์)", Code: "RPT-05", Page: "order/delivery-reports/schedule", Hint: "รายการถึงกำหนดส่ง ให้สโตร์จัดของ"),
            new("บันทึกการส่งของ", Code: "SCR-08", Page: "order/deliveries/record", Hint: "ใส่เลขที่บิลและจำนวนส่ง ตัดยอดค้างส่ง"), // บันทึกการส่งออก
            new("รายงานการส่งของ", SubMenu: 5, Hint: "ส่งอะไรไปแล้ว และยอดขาย"), // รายงานการส่งออก
            new("เพิ่มและแก้ไขรายการส่งของ", SubMenu: 10, Hint: "แก้รายการส่งที่บันทึกแล้ว หรือคีย์เอง"), // แก้ไขรายการส่งออก
            new("ประวัติใบ ORDER (ใครสร้าง ใครแก้)", Code: "ORDER-HISTORY", Page: "order/orders/history-log", IsNew: true, Hint: "ดูว่าใครสร้าง แก้ หรือลบใบ และเมื่อไร"), // ใหม่ UAT 2026-11-24
            new("ORDER แยกตามเขต และเลขล่าสุด", Code: "ORDER-BOARD", Page: "order/orders/by-territory", IsNew: true, Hint: "ดูเลขล่าสุดและสถานะของแต่ละเขต"), // ใหม่ 25/12/2569
        ]),
        new(17, "รับ ORDER", 2, // แยก SALE ORDER
        [
            new("ORDER ใหม่ เลขที่ออกอัตโนมัติ", Code: "SCR-04", Page: "order/orders/new", Hint: "ระบบออกเลขให้ตอนบันทึก"), // SALE ORDER ใหม่เลขที่เปลี่ยนอัตโนมัติ
            new("ORDER เก่าหรือใบ ORDER ของลูกค้า", Code: "SCR-05", Page: "order/orders/own", Hint: "กรอกเลขที่เอง สำหรับใบเก่าหรือใบของลูกค้า"), // SALE ORDER เก่าหรือใบ ORDER ของลูกค้า
            new("พิมพ์สรุปการรับ ORDER", Code: "RPT-06-1", Page: "order/reports/receipts-summary", Hint: "สรุปยอดรับตามช่วงวันที่"),
            new("รายงานการรับ ORDER ของแต่ละเขตการขาย", Code: "RPT-06-2", Page: "order/reports/receipts-territory", Hint: "ยอดรับแยกตามเขตการขาย"), // รายงานการรับ ORDER ของเซลแต่ละคน
            new("รายงานการรับ ORDER ตามชื่อลูกค้า", Code: "RPT-06-3", Page: "order/reports/receipts-customer", Hint: "ยอดรับของลูกค้าที่เลือก"),
        ]),
        new(9, "แก้ไขและลบ ORDER", 2,
        [
            new("เลือกตามเลขที่ ORDER", Code: "SCR-06-1", Page: "order/orders/edit/number", Hint: "แสดงเฉพาะใบที่ยังมียอดค้างส่ง"),
            new("เลือกตามวันที่ ORDER", Code: "SCR-06-2", Page: "order/orders/edit/date", Hint: "แสดงเฉพาะใบที่ยังมียอดค้างส่ง"),
            new("เลือกตามรหัสลูกค้า", Code: "SCR-06-3", Page: "order/orders/edit/customer", Hint: "แสดงเฉพาะใบที่ยังมียอดค้างส่ง"),
            new("แก้ไข ORDER ที่เขตการขายรับมาทั้งหมด", Code: "SCR-06-4", Page: "order/orders/edit/history", Hint: "แสดงทุกใบที่รับเข้ามา รวมใบที่ส่งครบแล้ว"), // แก้ไข ORDER ที่เซลรับมาทั้งหมด
            new("เพิ่มเขตการขาย", Code: "SCR-07-1", Page: "order/territories/new", Hint: "ลงทะเบียนเขตการขายใหม่"), // เพิ่มรายชื่อเซล
            new("แก้ไขและลบเขตการขาย", Code: "SCR-07-2", Page: "order/territories", Hint: "แก้ชื่อหรือลบเขตการขาย"), // แก้ไขและลบรายชื่อเซล
        ], Remarks:
        [
            "ลบในข้อ 1–3 = ปิดยอดค้างส่งเท่านั้น ใบยังอยู่ในประวัติ เลขยังถูกใช้",
            "ใบหายจริง (ขึ้นขีดฆ่า) เมื่อลบครบทั้งสองฝั่ง",
            "เลขกลับมาใช้ใหม่เมื่อใบหายจริง และเป็นเลขสูงสุดของเขต",
        ]),
        new(13, "ยอดค้างส่ง", 2, // ORDER ค้างส่ง
        [
            new("ยอดค้างส่งทั้งหมด", Code: "RPT-02", Page: "order/reports/backorder", Hint: "ใบไหนค้างอะไรบ้าง"), // ORDER ค้างส่งทั้งหมด
            new("ยอดค้างส่งรวม", Code: "RPT-03", Page: "order/reports/backorder-products", Hint: "สินค้าแต่ละตัวค้างรวมเท่าไร"), // ORDER ค้างส่งรวม
            new("ยอดค้างส่งตามลูกค้า", Code: "RPT-04-1", Page: "order/reports/backorder-customers", Hint: "ลูกค้าแต่ละรายรออะไร"), // ORDER ค้างส่งตามลูกค้า
            new("ยอดค้างส่งตามรุ่น", Code: "RPT-04-2", Page: "order/reports/backorder-models", Hint: "รุ่นไหนค้างเท่าไร"), // ORDER ค้างส่งตามรุ่น
            new("ยอดค้างส่งของเขตการขาย", Code: "RPT-04-3", Page: "order/reports/backorder-territory", Hint: "แต่ละเขตค้างอะไร"), // ORDER ค้างส่งของเซล
            new("สินค้าที่ลูกค้าสั่งซื้อ", Code: "RPT-04-4", Page: "order/reports/ordered-products", Hint: "ลูกค้าสั่งสินค้าอะไรบ้าง"),
            new("ยอดค้างส่งของลูกค้า", Code: "RPT-04-5", Page: "order/reports/backorder-product-customers", Hint: "สินค้าที่เลือก ค้างลูกค้ารายใด"), // ORDERค้างส่งของลูกค้า
        ]),
        new(5, "รายงานการส่งของ", 2, // รายงานการส่งออก
        [
            new("ใบรายงานการส่งสินค้า (การส่งของตามวันที่กำหนด)", Code: "RPT-07", Page: "order/delivery-reports/deliveries", Hint: "รายการส่งในช่วงวันที่ที่เลือก"), // ส่งออกตามวันที่กำหนด; UAT-46: the name of the printed sheet first, so it is found
            new("การส่งของตามลูกค้าและเขตการขาย", Code: "RPT-08-1", Page: "order/export-reports/customer-detail", Hint: "รายละเอียดการส่งแยกตามลูกค้า"), // ส่งออกตามลูกค้าและSALE
            new("การส่งของตามสินค้า", Code: "RPT-08-2", Page: "order/export-reports/product-summary", Hint: "ยอดส่งแยกตามสินค้า"), // ส่งออกตามสินค้า
            new("การส่งของตามชนิดสินค้า", Code: "RPT-08-3", Page: "order/export-reports/type-summary", Hint: "ยอดส่งแยกตามชนิดสินค้า"), // ส่งออกตามชนิดสินค้า (ยอดขายแต่ละชนิด RPT-09)
            new("สรุปการส่งของตามลูกค้า", Code: "RPT-08-4", Page: "order/export-reports/customer-summary", Hint: "ยอดรวมต่อลูกค้า"), // สรุปการส่งออกตามลูกค้า
            new("รายงานส่งผู้จัดการโรงงาน", Code: "RPT-08-5", Page: "order/delivery-reports/manager", Hint: "สรุปสำหรับผู้จัดการ"),
            new("รายงานการส่งของตามจังหวัด", Code: "RPT-08-6", Page: "order/export-reports/province", Hint: "ยอดส่งแยกตามจังหวัด"), // รายงานส่งออกตามจังหวัด
            new("สรุปการส่งของตามเขตการขายรายเดือน", Code: "RPT-08-7", Page: "order/export-reports/territory-months", Hint: "ยอดส่งของแต่ละเขต เดือนต่อเดือน"), // สรุปส่งออกตามเซล1..12
            new("ยอดขายของพนักงานขายแต่ละคน", Code: "RPT-09-1", Page: "order/export-reports/sales-person", Hint: "ยอดขายแยกตามพนักงานขาย"), // ยอดขายSALEแต่ละคน
        ]),
        new(10, "เพิ่มและแก้ไขรายการส่งของ", 2, // แก้ไขรายการส่งออก
        [
            new("แก้ไขตามเลขที่บิล", Code: "SCR-09-1", Page: "order/deliveries/edit/invoice", Hint: "ค้นด้วยเลขที่บิล แก้หรือเพิ่มรายการส่ง"),
            new("แก้ไขตามเลขที่ใบ ORDER", Code: "SCR-09-2", Page: "order/deliveries/edit/order", Hint: "ค้นด้วยเลข ORDER"),
            new("แก้ไขตามวันที่", Code: "SCR-09-3", Page: "order/deliveries/edit/date", Hint: "ค้นด้วยวันที่ส่ง"),
            new("คีย์รายการส่งของเอง", Code: "SCR-09-4", Page: "order/deliveries/key", IsNew: true, Hint: "คีย์หลายรายการในบิลเดียว"), // new (แก้ไข 25/12/2569)
        ], Remarks:
        [
            "ลบรายการส่งแล้ว ยอดค้างส่งของ ORDER ไม่ถูกคืนให้",
            "ปุ่มเพิ่มรายการส่ง ไม่เช็กและไม่ตัดยอดค้างส่ง",
            "คีย์เอง: ลำดับที่ไม่มียอดค้างส่ง จะเป็นรายการใหม่ ไม่ตัดยอด",
        ]),
        new(3, "ผลผลิต", 1,
        [
            new("บันทึกผลผลิต", SubMenu: 12, Hint: "คีย์ใบรายงานผลผลิตของแต่ละแผนก"),
            // The legacy Switchboard Items row points at เมนู 14 (QA), leaving เมนู 11 unreachable; the user decided
            // (#103) to follow screens.md and #121: เมนู 11.
            new("แก้ไขผลผลิต", SubMenu: 11, Hint: "แก้ใบรายงานผลผลิตที่บันทึกแล้ว"),
            new("รายงานผลผลิตและพิมพ์ใบโอน", Code: "RPT-10", Page: "order/production/print", Hint: "พิมพ์ใบรายงานผลผลิตและใบโอน"),
            new("รายงานผลผลิตประจำเดือนและผลผลิตรวม", Code: "RPT-16", Page: "order/yield-reports", Hint: "ยอดผลิตและเปอร์เซ็นต์เสียรายเดือน"),
            new("เปรียบเทียบ Lot การผลิต (ตรวจย้อนกลับ)", Code: "RPT-17", Page: "order/lot-trace", Hint: "ตรวจว่า Lot นี้มาจาก Lot ไหน"),
            new("เบิกเพื่อผลิต, แก้ไขใบเบิกงานระหว่างผลิตและพิมพ์รายงาน", Code: "SCR-13", Page: "order/stock/withdrawals", Hint: "บันทึกของที่เบิกออกจากสต็อกไปผลิตต่อ"), // เบิกเพื่อผลิต,แก้ไขใบเบิกและพิมพ์รายงาน
            new("สต็อกสินค้าคงเหลือและโอนผลผลิต", SubMenu: 4, Hint: "ดูยอดคงเหลือ และโอนผลผลิตเข้าสต็อก"), // STOCK คงเหลือโอนผลผลิตและNCR (NCR left out)
            new("ตัดสต็อกสินค้าสิ้นเดือน", SubMenu: 16, Hint: "ยกยอดสต็อกเมื่อปิดงวด"), // ตัดSTOCKสิ้นเดือน
            new("เพิ่มและแก้ไขสต็อกสินค้า", Code: "SCR-14", Page: "order/stock/entries", Hint: "เพิ่มหรือปรับรายการสต็อกด้วยมือ"), // เพิ่มและแก้ไขSTOCK
        ]),
        new(12, "บันทึกผลผลิต", 3,
        [
            new("บันทึกผลผลิตแผนกไดคาสท์", Code: "SCR-10-1", Page: "order/production/report/D", Hint: "คีย์ใบรายงานผลผลิตแผนกไดคาสท์"),
            new("บันทึกผลผลิตแผนกตกแต่ง", Code: "SCR-10-2", Page: "order/production/report/T", Hint: "คีย์ใบรายงานผลผลิตแผนกตกแต่ง"),
            new("บันทึกผลผลิตแผนกอัดผ้าเบรก", Code: "SCR-10-3", Page: "order/production/report/B", Hint: "คีย์ใบรายงานผลผลิตแผนกอัดผ้าเบรก"),
            new("บันทึกผลผลิตแผนกฝนผ้าเบรก", Code: "SCR-10-4", Page: "order/production/report/G", Hint: "คีย์ใบรายงานผลผลิตแผนกฝนผ้าเบรก"),
            new("บันทึกผลผลิตแผนกประกอบ", Code: "SCR-10-5", Page: "order/production/report/A", Hint: "คีย์ใบรายงานผลผลิตแผนกประกอบ"),
            new("บันทึกผลผลิตแผนกบรรจุ", Code: "SCR-10-6", Page: "order/production/report/P", Hint: "คีย์ใบรายงานผลผลิตแผนกบรรจุ"),
            new("บันทึกผลผลิตแผนกผ้าคลัทช์และดิสเบรก", Code: "SCR-10-7", Page: "order/production/report/K", Hint: "คีย์ใบรายงานผลผลิตแผนกผ้าคลัทช์และดิสเบรก"), // บันทีกผลผลิต… (typo)
        ]),
        new(11, "แก้ไขผลผลิต", 3,
        [
            new("แก้ไขตามเลขที่ใบรายงาน", Code: "SCR-11-1", Page: "order/production/edit/number", Hint: "ค้นด้วยเลขที่ใบรายงาน"),
            new("แก้ไขตามวันที่", Code: "SCR-11-2", Page: "order/production/edit/date", Hint: "ค้นด้วยวันที่ผลิต"),
        ]),
        new(4, "สต็อกสินค้าคงเหลือ", 3, // STOCK คงเหลือ
        [
            new("สต็อกสินค้าตามรหัสสินค้า", Code: "RPT-12", Page: "order/stock/reports/card", Hint: "สต็อกการ์ด เข้าออกและคงเหลือ"), // STOCK ตามรหัสสินค้า
            new("สต็อกสินค้าตามกลุ่มสินค้า", Code: "RPT-11", Page: "order/stock/reports/group", Hint: "ยอดคงเหลือแยกตามกลุ่ม"), // STOCK กลุ่มสินค้า
            new("โอนผลผลิตเข้าสต็อกสินค้า", Code: "SCR-16", Page: "order/stock/transfer", Hint: "นำผลผลิตตามช่วงวันที่เข้าสต็อก"), // โอนผลผลิตเข้าSTOCK
            new("พิมพ์สรุปสต็อกสินค้า", Code: "RPT-14", Page: "order/stock/opening-history", Hint: "สรุปยอดยกมาแต่ละงวด"), // พิมพ์สรุปSTOCK
        ], Remarks:
        [
            "โอนผลผลิตช่วงเดิมซ้ำได้ ระบบลบของช่วงนั้นแล้วสร้างใหม่",
            "ถ้าช่วงที่โอนทับงวดที่ตัดสต็อกแล้ว ให้ตรวจยอดก่อนใช้",
        ]),
        new(16, "ตัดสต็อกสินค้า", 3, // ตัดSTOCK
        [
            new("ตัดสต็อกสินค้าครั้งแรก", Code: "SCR-15-1", Page: "order/stock/close/first", Hint: "ปิดงวด ยกยอดคงเหลือไปงวดใหม่"), // ตัด STOCK ครั้งแรก
            new("ตัดสต็อกสินค้าซ้ำ (ต้องมีการโอนผลผลิตเข้าสต็อกสินค้าก่อน)", Code: "SCR-15-2", Page: "order/stock/close/again", Hint: "ใช้เมื่อแก้ผลผลิตของงวดที่ตัดไปแล้ว"), // ตัด STOCK ซ้ำ(ต้องมีการโอนผลผลิตเข้าSTOCKก่อน)
        ], Remarks:
        [
            "ตัดซ้ำต้องโอนผลผลิตของช่วงนั้นเข้าสต็อกก่อน",
            "รายการเบิกและรายการแก้มือของงวดที่ปิดแล้ว จะไม่ถูกนำกลับมา",
        ]),
        new(6, "รหัสแม่พิมพ์", 1, // รหัสพิมพ์
        [
            new("เพิ่มรหัสแม่พิมพ์", Code: "SCR-17-1", Page: "order/molds/new", Hint: "ลงทะเบียนแม่พิมพ์ใหม่"),
            new("แก้ไขและพิมพ์รหัสแม่พิมพ์", Code: "SCR-17-2", Page: "order/molds", Hint: "ค้นหา แก้ไข และพิมพ์แม่พิมพ์"),
            new("ตัดยอดแม่พิมพ์", Code: "SCR-18", Page: "order/molds/cut", Hint: "สะสมยอดใช้พิมพ์จากผลผลิต"), // ตัดSTOCKแม่พิมพ์
            new("รายงานยอดแม่พิมพ์", Code: "RPT-15", Page: "order/molds/usage-report", Hint: "ยอดใช้สะสมของแต่ละพิมพ์"), // รายงานSTOCKแม่พิมพ์
            new("รหัสเครื่องจักร", Code: "SCR-19", Page: "order/machines", Hint: "ทะเบียนเครื่องจักรที่ใช้ในใบผลผลิต"),
        ]),
        new(15, "QA พิมพ์รายงานการตรวจสอบ", 1, // QA1
        [
            new("ผลผลิต", SubMenu: 14, Hint: "เลือกบรรทัดผลผลิตแล้วพิมพ์ใบตรวจ"),
            new("แม่พิมพ์", Code: "RPT-20", Page: "order/qa/mold", Hint: "ใบตรวจชิ้นงานจากแม่พิมพ์ใหม่"),
            new("ชนิดเอกสารใบตรวจ QA และจำนวนสุ่ม", Code: "QA-1", Page: "order/qa/document-types", IsNew: true, Hint: "ตั้งแบบใบตรวจและจำนวนสุ่ม"), // new: the templates of the sheets (#128)
            new("สเปคตรวจรายรุ่น QA", Code: "QA-2", Page: "order/qa/specs", IsNew: true, Hint: "ตั้งค่าที่ต้องตรวจของแต่ละรุ่น"), // new: the specs of each model (#128)
            new("สินค้าที่ส่งของ", Code: "RPT-07-1", Page: "order/delivery-reports/deliveries", Hint: "รายการส่งในช่วงวันที่ที่เลือก"), // สินค้าส่งออก (the same form as เมนู 5 "ส่งออกตามวันที่กำหนด")
        ]),
        new(14, "QA ผลผลิต", 15, // QA
        [
            new("ไดคาสท์", Code: "SCR-12-1", Page: "order/qa/production/D", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกไดคาสท์"),
            new("ตกแต่ง", Code: "SCR-12-2", Page: "order/qa/production/T", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกตกแต่ง"),
            new("อัดผ้าเบรก", Code: "SCR-12-3", Page: "order/qa/production/B", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกอัดผ้าเบรก"),
            new("ฝนผ้าเบรก", Code: "SCR-12-4", Page: "order/qa/production/G", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกฝนผ้าเบรก"),
            new("ประกอบ", Code: "SCR-12-5", Page: "order/qa/production/A", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกประกอบ"),
            new("ผ้าคลัทช์และดิสเบรก", Code: "SCR-12-6", Page: "order/qa/production/K", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกผ้าคลัทช์และดิสเบรก"),
            new("บรรจุ", Code: "SCR-12-7", Page: "order/qa/production/P", Hint: "เลือกบรรทัดสุ่มตรวจและพิมพ์ใบของแผนกบรรจุ"),
        ]),
    ]);
}
