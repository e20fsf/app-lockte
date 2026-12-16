using Lockte.SharedKernel.Persistence;

namespace Lockte.Purch.Data;

/// <summary>
/// ค่าตั้งค่าของ module จัดซื้อและวัตถุดิบ — the values the legacy hard-coded (data-model "ค่าที่ hard-code"). One row;
/// until someone saves it the defaults of <see cref="PurchSettingsDefaults"/> apply. Internal to the module: others read
/// <see cref="PurchSettingsDto"/> from <see cref="PurchSettingsDirectory"/>.
/// </summary>
internal sealed class PurchSettings : IAudited
{
    public int Id { get; set; }
    /// <summary>อัตรา VAT เป็นสัดส่วน (0.07 = 7%).</summary>
    public decimal VatRate { get; set; }
    /// <summary>เกณฑ์ใบสั่งซื้อเล็ก (บาท): ใบที่ยอดต่ำกว่านี้อยู่ใน RPT-11 (BR-063).</summary>
    public decimal SmallOrderLimit { get; set; }
    /// <summary>ผู้อนุมัติใบสั่งซื้อเล็ก; blank until set (no person's name is kept in the repository).</summary>
    public string? SmallOrderApprover { get; set; }
    /// <summary>prefix รหัสที่ไม่ยกยอดตอนตัดสต็อก, คั่นด้วย comma (BR-042).</summary>
    public string NoCarryPrefixes { get; set; } = "";
    /// <summary>เกณฑ์เกรด A/B/C เป็นเปอร์เซ็นต์ (BR-050); below C is D.</summary>
    public decimal GradeA { get; set; }
    public decimal GradeB { get; set; }
    public decimal GradeC { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => "ค่าตั้งค่า";
}

/// <summary>กลุ่มสินค้าซื้อมาขาย (BR-062): รหัสขึ้นต้น → ชื่อกลุ่ม, in the order the report prints them.</summary>
internal sealed class ResaleGroup : IAudited
{
    public int Id { get; set; }
    /// <summary>รหัสขึ้นต้น, lower case, unique.</summary>
    public string Prefix { get; set; } = "";
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Prefix;
}

/// <summary>
/// ผู้ขาย (T-SP, SCR-02): the one register of suppliers, shared by the whole system (calibration uses it later).
/// Internal to the module: others see <see cref="SupplierDto"/> from <see cref="SupplierDirectory"/>.
/// </summary>
internal sealed class Supplier : IAudited
{
    public int Id { get; set; }
    /// <summary>รหัสผู้ขาย (upper case, unique — the legacy allowed repeats, DQ-01).</summary>
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Address1 { get; set; }
    /// <summary>ที่อยู่บรรทัด 2: เขต(อำเภอ)และจังหวัด.</summary>
    public string? Address2 { get; set; }
    public string? Tel1 { get; set; }
    public string? Tel2 { get; set; }
    public string? Fax { get; set; }
    /// <summary>ชื่อผู้ติดต่อ (MG).</summary>
    public string? Contact { get; set; }
    /// <summary>เครดิตเป็นจำนวนวัน; 0 = เงินสด; null = not stated.</summary>
    public int? CreditDays { get; set; }
    /// <summary>คิด VAT หรือไม่ (YES/NO).</summary>
    public bool Vat { get; set; }
    /// <summary>ประเภทผลิตภัณฑ์ (free text).</summary>
    public string? ProductType { get; set; }
    /// <summary>ประเภทธุรกิจ, one of <see cref="SupplierBusinessType"/> (kept as text, as the legacy did).</summary>
    public string? BusinessType { get; set; }
    /// <summary>ผู้ขายมีใบรับรองระบบคุณภาพ (มี/ไม่มี).</summary>
    public bool Certificate { get; set; }
    /// <summary>ใช้ในการผลิต (ใช่/ไม่ใช่): ใช่ = in the approved list and evaluated.</summary>
    public bool UsedInProduction { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Code;
}

/// <summary>ตัวเลือกเครดิต (T-CREDIT): a number of days, 0 = เงินสด.</summary>
internal sealed class SupplierCreditOption : IAudited
{
    public int Id { get; set; }
    public int Days { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Days == 0 ? "เงินสด" : Days.ToString();
}

/// <summary>ตัวเลือกประเภทธุรกิจ (T-ประเภทธุรกิจ).</summary>
internal sealed class SupplierBusinessType : IAudited
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Name;
}

/// <summary>
/// วัตถุดิบ (T-MTR_NAME, SCR-17): the register of purchasable items — วัตถุดิบ, spare parts, services, สินค้าซื้อมาขาย.
/// The fields the legacy no longer used (U_PACK, CATEGORY, MAXIMUM, R-W, REMARK) are not kept (Q-11).
/// </summary>
internal sealed class Material : IAudited
{
    public int Id { get; set; }
    /// <summary>รหัสวัตถุดิบ (upper case, unique), e.g. <c>R0019</c>.</summary>
    public string Code { get; set; } = "";
    /// <summary>ชื่อวัตถุดิบ; need not be unique (DQ-02).</summary>
    public string Name { get; set; } = "";
    /// <summary>หน่วยนับ.</summary>
    public string? Unit { get; set; }
    /// <summary>จุดสั่งซื้อต่ำสุด (MINIMUM): shown in the list only.</summary>
    public decimal? MinimumQuantity { get; set; }
    /// <summary>ราคาล่าสุดต่อหน่วย ไม่รวม VAT (COST); the goods receipt overwrites it (BR-031).</summary>
    public decimal Cost { get; set; }
    /// <summary>ผู้ขายล่าสุด; set by the goods receipt, shown read-only here.</summary>
    public int? LatestSupplierId { get; set; }
    public Supplier? LatestSupplier { get; set; }
    /// <summary>วัตถุดิบหลัก (INCOMING = ใช่): decides stock entry and incoming reports (BR-003).</summary>
    public bool IsMain { get; set; }
    /// <summary>ราคาซื้อคืนส่วนเกินต่อ กก. (BUY): only for recycled aluminium (BR-060).</summary>
    public decimal BuyBackPrice { get; set; }
    /// <summary>สินค้าของ module ผลิต for a สินค้าซื้อมาขาย (ข้อสมมติ ญ); checked on save, no database key across modules.</summary>
    public int? ProductId { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Code;
}

/// <summary>กลุ่มรหัสวัตถุดิบ (T-รหัสตัวแรกของวัตถุดิบ): a code prefix the list can be printed by (RPT-28).</summary>
internal sealed class MaterialGroup : IAudited
{
    public int Id { get; set; }
    /// <summary>รหัสขึ้นต้น, upper case (the legacy wrote them as patterns like <c>E0*</c>).</summary>
    public string Prefix { get; set; } = "";
    public string? Name { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Prefix;
}

/// <summary>
/// prefix เลขที่ใบขอซื้อของแผนก (T-รายชื่อแผนก.CODE, SCR-10). The แผนก itself is the register of module องค์กร, so only its id is kept
/// (checked on save; no database key across modules); the prefix is data (<c>B</c>, <c>DM</c>…), not a search pattern (Q-17).
/// </summary>
internal sealed class DepartmentPrefix : IAudited
{
    public int Id { get; set; }
    public int DepartmentId { get; set; }
    /// <summary>Upper case, unique across departments.</summary>
    public string Prefix { get; set; } = "";

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Prefix;
}

/// <summary>ผู้จัดซื้อ (T-PURC): the place that issues purchase orders — a code (<c>F</c>, <c>O</c>) and a name (โรงงาน, สำนักงานสีลม).</summary>
internal sealed class PurchasingLocation : IAudited
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Code;
}

/// <summary>ข้อความเหตุผลในการขอซื้อที่เลือกได้ (T-เหตุผลในการขอซื้อ); the form also takes free text.</summary>
internal sealed class RequestReason : IAudited
{
    public int Id { get; set; }
    public string Text { get; set; } = "";

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Text;
}

/// <summary>ข้อความหมายเหตุที่เลือกได้ (T-หมายเหตุ); the form also takes free text.</summary>
internal sealed class RequestNote : IAudited
{
    public int Id { get; set; }
    public string Text { get; set; } = "";

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Text;
}

/// <summary>
/// ตัวนับเลขเอกสาร: the last number issued for a series (<c>PR:B69</c> = ใบขอซื้อ ของ prefix B ปี 69). Not audited — a system counter;
/// moved only by <see cref="DocumentNumbers"/> under a lock, so two users never get the same number (AC-34).
/// </summary>
internal sealed class DocumentCounter
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public int Last { get; set; }
}

/// <summary>ใบขออนุมัติสั่งซื้อ (หัวใบ, SCR-04): หนึ่งแผนก หนึ่งเลขที่ หลายรายการ.</summary>
internal sealed class PurchaseRequest : IAudited
{
    public int Id { get; set; }
    /// <summary>เลขที่ใบขอซื้อ <c>&lt;prefix&gt;&lt;YY&gt;-&lt;NNNN&gt;</c>, unique.</summary>
    public string RequestNo { get; set; } = "";
    public DateOnly RequestDate { get; set; }
    /// <summary>แผนกที่ขอซื้อ of module องค์กร (checked on save; no database key across modules).</summary>
    public int DepartmentId { get; set; }
    /// <summary>วันที่ต้องการ (DELI_D).</summary>
    public DateOnly? DesiredDate { get; set; }
    /// <summary>ผู้จัดซื้อ (F/O).</summary>
    public string? PurchasingLocation { get; set; }
    /// <summary>เหตุผลในการขอซื้อ (pick or free text).</summary>
    public string? Reason { get; set; }
    public string? Note { get; set; }
    public List<PurchaseRequestLine> Lines { get; set; } = [];

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => RequestNo;
}

/// <summary>รายการของใบขอซื้อ. Name and unit are the document's own text, copied from the register but editable (DQ-04).</summary>
internal sealed class PurchaseRequestLine : IAudited
{
    public int Id { get; set; }
    public int PurchaseRequestId { get; set; }
    public PurchaseRequest? PurchaseRequest { get; set; }
    /// <summary>ลำดับรายการ.</summary>
    public int LineNo { get; set; }
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    public string MaterialName { get; set; } = "";
    public string? Unit { get; set; }
    public decimal Quantity { get; set; }
    /// <summary>ราคาต่อหน่วย (ราคาล่าสุดในทะเบียนตอนขอซื้อ).</summary>
    public decimal UnitPrice { get; set; }
    /// <summary>จำนวนเงินรายการ = ราคา × จำนวน (BR-022 ข้อ 1, RND-B).</summary>
    public decimal NetAmount { get; set; }
    /// <summary>นน.ถัง (WEIGHT): aluminium work (BR-060).</summary>
    public decimal? TankWeight { get; set; }
    /// <summary>
    /// จำนวนที่เคยสั่งซื้อแต่ใบสั่งซื้อถูกลบ: still counts as ordered, so a deleted order does not hand the line back to be ordered (BR-025 ⚠ — a new request is needed).
    /// </summary>
    public decimal AbandonedQuantity { get; set; }
    /// <summary>ผู้อนุมัติ (user name) and when; both null = รออนุมัติ. New in the web system (#509) — the legacy approved on paper.</summary>
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => PurchaseRequest?.RequestNo ?? "";
}

/// <summary>
/// ใบสั่งซื้อ (หัวใบ, SCR-05): one supplier, VAT at the head. The supplier's name, address, phone, fax and credit are the document's own copy
/// (filled from the register, editable); <see cref="Subtotal"/>, <see cref="Tax"/> and <see cref="Total"/> are BR-022 as printed.
/// </summary>
internal sealed class PurchaseOrder : IAudited
{
    public int Id { get; set; }
    /// <summary>เลขที่ใบสั่งซื้อ <c>&lt;YY พ.ศ.&gt;&lt;NNNN&gt;</c> (e.g. 690988), unique.</summary>
    public string OrderNo { get; set; } = "";
    public DateOnly OrderDate { get; set; }
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string SupplierName { get; set; } = "";
    public string? SupplierAddress1 { get; set; }
    public string? SupplierAddress2 { get; set; }
    public string? SupplierTel { get; set; }
    public string? SupplierFax { get; set; }
    /// <summary>เครดิตเป็นจำนวนวัน (เงินสด = 0).</summary>
    public int? CreditDays { get; set; }
    /// <summary>คิด VAT (VAT ไม่ใช่ NO).</summary>
    public bool ChargesVat { get; set; }
    /// <summary>ผู้จัดซื้อ (F/O).</summary>
    public string? PurchasingLocation { get; set; }
    public string? Reason { get; set; }
    public string? Note { get; set; }
    /// <summary>ยอดก่อนภาษี.</summary>
    public decimal Subtotal { get; set; }
    /// <summary>ภาษีมูลค่าเพิ่ม (TA).</summary>
    public decimal Tax { get; set; }
    /// <summary>ยอดรวมทั้งสิ้น (TO).</summary>
    public decimal Total { get; set; }
    public List<PurchaseOrderLine> Lines { get; set; } = [];

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => OrderNo;
}

/// <summary>รายการของใบสั่งซื้อ: points at the request line it orders from (one request line can be ordered many times, from many suppliers).</summary>
internal sealed class PurchaseOrderLine : IAudited
{
    public int Id { get; set; }
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public int LineNo { get; set; }
    public int PurchaseRequestLineId { get; set; }
    public PurchaseRequestLine? PurchaseRequestLine { get; set; }
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    public string MaterialName { get; set; } = "";
    public string? Unit { get; set; }
    /// <summary>จำนวนที่ขอ (PR_QTY) ตอนออกใบ.</summary>
    public decimal RequestedQuantity { get; set; }
    /// <summary>จำนวนสั่งซื้อ (PO_QTY).</summary>
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    /// <summary>จำนวนเงินรายการ = ราคา × จำนวนสั่ง.</summary>
    public decimal NetAmount { get; set; }
    /// <summary>ยอดรายการรวม VAT (TAX, BR-022 ข้อ 6).</summary>
    public decimal TaxIncludedAmount { get; set; }
    /// <summary>วันที่ต้องการของ (DELI_D) จากใบขอซื้อ.</summary>
    public DateOnly? DesiredDate { get; set; }
    /// <summary>แผนกที่ขอซื้อ (of องค์กร).</summary>
    public int DepartmentId { get; set; }
    /// <summary>
    /// ผู้ขายยกเลิกการส่ง (BR-033): the line is no longer waited for — it leaves ยอดค้างรับ — but stays on the order, whose number is untouched (AC-37).
    /// </summary>
    public bool ReceivingCancelled { get; set; }
    /// <summary>เหตุผลที่ยกเลิกยอดค้างรับ (ไม่บังคับ). Null while the line is waited for.</summary>
    public string? ReceivingCancelReason { get; set; }
    /// <summary>ใครยกเลิกยอดค้างรับ; null when the line was closed by the system (history corrected after a full receipt, AC-38) or imported.</summary>
    public string? ReceivingCancelledBy { get; set; }
    public DateTimeOffset? ReceivingCancelledAt { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => PurchaseOrder?.OrderNo ?? "";
}

/// <summary>
/// สมุดสต็อกวัตถุดิบ (T-Stock, BR-041): one row per movement of a material — the one source of the balance that receiving, issuing and ตัดสต็อก share.
/// Balance of a material = Σ <see cref="Quantity"/> of the rows not yet closed. Internal to the module: others read through <see cref="StockDirectory"/>.
/// </summary>
internal sealed class StockEntry : IAudited
{
    public int Id { get; set; }
    public DateOnly EntryDate { get; set; }
    /// <summary>เลขที่เอกสาร: เลขที่ใบเบิก for an issue; blank for a receipt.</summary>
    public string? DocumentNo { get; set; }
    /// <summary>ลำดับรายการในเอกสาร.</summary>
    public string? DocumentLineNo { get; set; }
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    /// <summary>จำนวน: + in, − out; may take the balance below zero (ข้อสมมติ ข).</summary>
    public decimal Quantity { get; set; }
    public StockEntryKind Kind { get; set; }
    /// <summary>ผู้ขาย of a receipt (T-Stock.EMP_ID of a receipt row).</summary>
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    /// <summary>พนักงานผู้เบิก of module พนักงาน (checked on save; no database key across modules).</summary>
    public int? EmployeeId { get; set; }
    /// <summary>ราคาต่อหน่วยตอนรับ (receipts only).</summary>
    public decimal? UnitPrice { get; set; }
    /// <summary>หมายเหตุ: what the user types.</summary>
    public string? Note { get; set; }
    /// <summary>ปิดงวดแล้ว: set by ตัดสต็อก (BR-042); a closed row no longer counts in the balance and cannot be edited.</summary>
    public bool IsClosed { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Material?.Code ?? MaterialId.ToString();
}

/// <summary>
/// การรับของ (BR-030, BR-031): a row of its own for each delivery of a purchase order line — a line can be received in several parts. Whether it was on time (ส่งทัน)
/// is not stored: it is the line's วันที่ต้องการ against <see cref="ReceiveDate"/>, so it follows whichever of the two dates is edited (DQ-11).
/// </summary>
internal sealed class GoodsReceipt : IAudited
{
    public int Id { get; set; }
    public int PurchaseOrderLineId { get; set; }
    public PurchaseOrderLine? PurchaseOrderLine { get; set; }
    /// <summary>วันที่รับ (RE_DATE).</summary>
    public DateOnly ReceiveDate { get; set; }
    /// <summary>จำนวนรับ (RE_QTY).</summary>
    public decimal Quantity { get; set; }
    /// <summary>เลขที่ใบส่งสินค้า and its ลำดับ.</summary>
    public string? InvoiceNo { get; set; }
    public string? InvoiceLineNo { get; set; }
    public decimal UnitPrice { get; set; }
    /// <summary>จำนวนเงิน = ราคา × จำนวนรับ (RND-B).</summary>
    public decimal NetAmount { get; set; }
    /// <summary>ผู้ขายที่ส่ง (the order's by default).</summary>
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    /// <summary>อื่น ๆ (ส่งคืน): CREM.</summary>
    public string? ReturnNote { get; set; }
    /// <summary>วัตถุดิบที่รับ (the order line's, or the one the history was corrected to) with the name and unit as the document shows them (DQ-04).</summary>
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    public string MaterialName { get; set; } = "";
    public string? Unit { get; set; }
    /// <summary>
    /// ผลตรวจ ไม่ผ่าน (BR-032): kept as evidence for the supplier's evaluation, not counted as received — the order stays waiting for the full quantity — and never goes into the stock.
    /// </summary>
    public bool Failed { get; set; }
    /// <summary>LOT # that QA writes after the receipt (BR-035); the supplier evaluation counts only receipts that have one (BR-050).</summary>
    public string? Lot { get; set; }
    /// <summary>ใบรับรอง มี/ไม่มี (NOPASS); null = not filled in yet.</summary>
    public bool? HasCertificate { get; set; }
    /// <summary>หมายเหตุผลตรวจ QA (RESULT).</summary>
    public string? QaNote { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => PurchaseOrderLine?.PurchaseOrder?.OrderNo ?? PurchaseOrderLineId.ToString();
}

/// <summary>
/// ยอดยกมารายวัตถุดิบต่อวันตัดสต็อก (T-ต้นงวดP_ST, BR-042 ขั้น 8): what ตัดสต็อก carried forward on <see cref="CutDate"/>, kept for the report of that cut (RPT-26).
/// A cut of the same date replaces the ones of that date.
/// </summary>
internal sealed class StockPeriodBalance : IAudited
{
    public int Id { get; set; }
    public DateOnly CutDate { get; set; }
    public int MaterialId { get; set; }
    public Material? Material { get; set; }
    public decimal Quantity { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => CutDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// ผลนับประเมินผู้ขาย (T-ประเมินผู้ขาย, BR-050): the counts of one supplier over one period of evaluation, with the two service points the user gave. The supplier is
/// referred to by id, not by name (Q-47). The scores and the grade are not stored — they are worked out from these (see <see cref="SupplierScore"/>).
/// </summary>
internal sealed class SupplierEvaluation : IAudited
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    /// <summary>ไตรมาส 1–4 (the summary of a quarter, RPT-09, picks by it — AC-44).</summary>
    public int Quarter { get; set; }
    /// <summary>จำนวนรายการรับที่ผ่าน (EXPR1).</summary>
    public int Passed { get; set; }
    /// <summary>ไม่ผ่าน = ใบ NCR (EXPR2).</summary>
    public int Failed { get; set; }
    /// <summary>มีใบรับรอง (EXPR3).</summary>
    public int WithCertificate { get; set; }
    /// <summary>ไม่มีใบรับรอง (EXPR4).</summary>
    public int WithoutCertificate { get; set; }
    /// <summary>ส่งทัน (EXPR5).</summary>
    public int OnTime { get; set; }
    /// <summary>ส่งไม่ทัน (EXPR6).</summary>
    public int Late { get; set; }
    /// <summary>คะแนนบริการ 1 (ฟัง-ตอบปัญหา) and 2 (ตอบสนองข้อร้องเรียน), 1–5.</summary>
    public int Point1 { get; set; }
    public int Point2 { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => SupplierId + ":" + FromDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
