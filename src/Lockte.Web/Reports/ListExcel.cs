using Lockte.Org;
using Lockte.Prod;
using Lockte.Purch;
using Lockte.Sales;
using Lockte.SharedKernel;
using Lockte.Web.Reports.Order;
using Lockte.Web.Reports.Purch;

namespace Lockte.Web.Reports;

/// <summary>
/// "ส่งออก Excel" of the list screens: the file holds the rows the list on the screen shows, in its order and with its columns. Each screen and its file
/// use the same filter method here, and the button passes what was typed and chosen in the address.
/// </summary>
public static class ListExcel
{
    private static bool Matches(string? search, string code, string name)
        => string.IsNullOrWhiteSpace(search)
            || code.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>The address of a list's Excel file with what narrows the list; blanks are left out.</summary>
    public static string Href(string path, params (string Name, string? Value)[] filters)
    {
        var query = string.Join('&', filters.Where(f => !string.IsNullOrWhiteSpace(f.Value)).Select(f => $"{f.Name}={Uri.EscapeDataString(f.Value!.Trim())}"));
        return query.Length == 0 ? path : $"{path}?{query}";
    }

    public static IReadOnlyList<MaterialDto> Materials(IEnumerable<MaterialDto> all, string? group, string? search)
        => NameOrder.ByName(all.Where(m => string.IsNullOrEmpty(group) || m.Code.StartsWith(group, StringComparison.OrdinalIgnoreCase))
            .Where(m => Matches(search, m.Code, m.Name)), m => m.Name, m => m.Code).ToList();

    public static IReadOnlyList<SupplierDto> Suppliers(IEnumerable<SupplierDto> all, string? search)
        => NameOrder.ByName(all.Where(s => Matches(search, s.Code, s.Name)), s => s.Name, s => s.Code).ToList();

    public static IReadOnlyList<MachineDto> Machines(IEnumerable<MachineDto> all, string? search)
        => all.Where(m => Matches(search, m.Code, m.Name)).ToList();

    public static IReadOnlyList<MoldDto> Molds(IEnumerable<MoldDto> all, bool inUseOnly, string? search)
        => all.Where(m => !inUseOnly || m.InUse).Where(m => Matches(search, m.Code, m.Name)).ToList();

    private static SummaryTable Table(string title, IEnumerable<(string Name, string? Value)> filters, string[] headers, IEnumerable<object?[]> rows, params int[] money)
    {
        var filter = string.Join(" · ", filters.Where(f => !string.IsNullOrWhiteSpace(f.Value)).Select(f => $"{f.Name} {f.Value!.Trim()}"));
        var columns = new[] { new SummaryColumn("ที่", SummaryFormat.Integer) }
            .Concat(headers.Select((h, i) => new SummaryColumn(h, money.Contains(i) ? SummaryFormat.Money : SummaryFormat.Text))).ToList();
        return new SummaryTable(ReportHtml.Company, filter.Length == 0 ? title : $"{title}\n{filter}", columns,
            rows.Select((r, i) => new object?[] { i + 1 }.Concat(r).ToArray()).ToList());
    }

    public static SummaryTable MaterialsTable(IEnumerable<MaterialDto> all, string? group, string? search)
        => Table("รายชื่อวัตถุดิบ", [("กลุ่มรหัส", string.IsNullOrEmpty(group) ? null : group + "*"), ("ค้นหา", search)],
            ["รหัส", "ชื่อวัตถุดิบ", "หน่วย", "ราคา", "หลัก", "ผู้ขายล่าสุด"],
            Materials(all, group, search).Select(m => new object?[] { m.Code, m.Name, m.Unit, m.Cost, m.IsMain ? "ใช่" : "", m.LatestSupplierName }), 3);

    /// <summary>The supplier menu's "ตามรหัส" / "ตามชื่อ": what the search leaves, in the order chosen.</summary>
    public static SummaryTable SuppliersTable(IEnumerable<SupplierDto> all, string? search, bool byName)
    {
        var shown = Suppliers(all, search);
        var rows = byName ? shown : shown.OrderBy(s => s.Code, StringComparer.Ordinal).ToList();
        return Table(byName ? ListReports.SupplierByNameTitle : ListReports.SupplierByCodeTitle, [("ค้นหา", search)], ["รหัส", "ชื่อ", "โทรศัพท์", "เครดิต", "VAT", "ใช้ในการผลิต"],
            rows.Select(s => new object?[] { s.Code, s.Name, s.Tel1, s.CreditText, s.Vat ? "YES" : "NO", s.UsedInProduction ? "ใช่" : "ไม่ใช่" }));
    }

    /// <summary>ทะเบียนผู้ขาย (ASL) as a file: the rows and columns of the printed register, whatever is typed in the search.</summary>
    public static SummaryTable ApprovedSuppliersTable(IReadOnlyList<SupplierDto> all)
        => Table(SupplierDocumentReports.ApprovedTitle, [], ["รหัส", "ชื่อผู้ขาย", "ที่อยู่", "โทรศัพท์", "FAX", "ผู้ติดต่อ", "เครดิต (วัน)"],
            SupplierDocumentReports.Approved(all).Rows.Select(s => new object?[] { s.Code, s.Name, $"{s.Address1} {s.Address2}".Trim(), s.Tel1, s.Fax, s.Contact, s.CreditText }));

    public static SummaryTable CustomersTable(IEnumerable<CustomerDto> shown, string? search)
        => Table("รายชื่อลูกค้า", [("ค้นหา", search)], ["รหัส", "ชื่อ", "เครดิต", "จังหวัด", "เขต"],
            shown.Select(c => new object?[] { c.Code, c.Name, c.CreditText, c.Province, c.SalesTerritoryCode }));

    public static SummaryTable MachinesTable(IEnumerable<MachineDto> all, string? search)
        => Table("รายชื่อเครื่องจักร", [("ค้นหา", search)], ["รหัส", "ชื่อ", "แผนก"],
            Machines(all, search).Select(m => new object?[] { m.Code, m.Name, m.DepartmentName }));

    public static SummaryTable MoldsTable(IEnumerable<MoldDto> all, IReadOnlyList<DepartmentDto> departments, bool inUseOnly, string? search)
        => Table("รายชื่อแม่พิมพ์", [("สถานะ", inUseOnly ? "ที่ยังใช้งานอยู่" : null), ("ค้นหา", search)], ["รหัส", "ชื่อ", "แผนก", "เริ่มใช้", "เลิกใช้", "เจ้าของ"],
            Molds(all, inUseOnly, search).Select(m => new object?[]
            {
                m.Code, m.Name, departments.FirstOrDefault(d => d.Id == m.DepartmentId)?.Name,
                m.StartDate is { } s ? ThaiDate.Format(s) : "", m.EndDate is { } e ? ThaiDate.Format(e) : "", m.Owner,
            }));

    public static SummaryTable TerritoriesTable(IEnumerable<SalesTerritoryDto> all)
        => Table("รายชื่อเขตการขาย", [], ["รหัสเขต", "ชื่อ", "พนักงานขาย"],
            all.Select(t => new object?[] { t.Code, t.Name, t.EmployeeCode is null ? "" : $"{t.EmployeeCode}  {t.EmployeeName}" }));

    public static IResult File(SummaryTable table, string name) => Results.File(XlsxWriter.Write(table), XlsxWriter.ContentType, $"{name}.xlsx");
}
