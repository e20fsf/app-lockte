using Lockte.Purch;
using Lockte.SharedKernel;
using Lockte.Web.Accounts;
using Lockte.Web.Reports.Order;

namespace Lockte.Web.Reports.Purch;

/// <summary>RPT-28 (by รหัส, one กลุ่มรหัส or all) / RPT-29 (by ชื่อ): the register of materials.</summary>
public sealed record MaterialListReport(string? Group, bool ByName, IReadOnlyList<MaterialDto> Rows);

/// <summary>RPT-30 (by รหัส) / RPT-31 (by ชื่อ): the register of suppliers.</summary>
public sealed record SupplierListReport(bool ByName, IReadOnlyList<SupplierDto> Rows);

/// <summary>
/// รายชื่อวัตถุดิบ (RPT-28, 29) และรายชื่อผู้ขาย (RPT-30, 31; #263), ระดับ B. By รหัส the codes run in plain order; by ชื่อ the Thai collation puts the names in dictionary order, the
/// leading vowels not counting, as the legacy did.
/// </summary>
public static class ListReports
{
    public const string MaterialByCodeTitle = "รายชื่อวัตถุดิบเรียงตามรหัส";
    public const string MaterialByNameTitle = "รายชื่อวัตถุดิบเรียงตามชื่อ";
    public const string SupplierByCodeTitle = "รายชื่อผู้ขายเรียงตามรหัส";
    public const string SupplierByNameTitle = "รายชื่อผู้ขายเรียงตามชื่อ";


    public static MaterialListReport Materials(IReadOnlyList<MaterialDto> all, string? group, bool byName)
    {
        var prefix = string.IsNullOrWhiteSpace(group) ? null : group.Trim().TrimEnd('*');
        var rows = all.Where(m => prefix is null || m.Code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        return new MaterialListReport(prefix, byName, (byName ? NameOrder.ByName(rows, m => m.Name, m => m.Code) : rows.OrderBy(m => m.Code, StringComparer.Ordinal)).ToList());
    }

    /// <summary>"ส่งออก Excel" of the material screen, laid out as the legacy list the user showed: every material by รหัส; ที่, รหัส, ชื่อ, หน่วย, ราคา under the company and report names.</summary>
    public static SummaryTable MaterialsTable(IReadOnlyList<MaterialDto> all)
        => new(ReportHtml.Company, MaterialByCodeTitle,
            [new("ที่", SummaryFormat.Integer), new("รหัส"), new("ชื่อวัตถุดิบ"), new("หน่วย"), new("ราคา", SummaryFormat.Money)],
            Materials(all, null, byName: false).Rows
                .Select((m, i) => new object?[] { i + 1, m.Code, m.Name, m.Unit, m.Cost })
                .ToList());

    public static SupplierListReport Suppliers(IReadOnlyList<SupplierDto> all, bool byName)
        => new(byName, (byName ? NameOrder.ByName(all, s => s.Name, s => s.Code) : all.OrderBy(s => s.Code, StringComparer.Ordinal)).ToList());

    public static RouteGroupBuilder MapListReports(this RouteGroupBuilder reports)
    {
        var group = reports.MapGroup("/purch/lists");

        group.MapGet("/materials", async (bool? byName, string? group, MaterialDirectory materials, HttpContext http, ReportPrinter printer, CancellationToken cancellationToken) =>
        {
            var report = Materials(await materials.GetAllAsync(), group, byName == true);
            var pdf = await printer.PrintAsync<MaterialListView>(report.ByName ? MaterialByNameTitle : MaterialByCodeTitle, Paper.A4Portrait, new() { ["Report"] = report },
                AccountClaims.DisplayNameOf(http.User), cancellationToken: cancellationToken);
            return ReportsRegistration.Pdf(http, pdf, report.ByName ? "รายชื่อวัตถุดิบตามชื่อ" : "รายชื่อวัตถุดิบตามรหัส");
        });

        group.MapGet("/materials/excel", async (MaterialDirectory materials) =>
            Results.File(XlsxWriter.Write(MaterialsTable(await materials.GetAllAsync())), XlsxWriter.ContentType, "รายชื่อวัตถุดิบ.xlsx"));

        group.MapGet("/suppliers", async (bool? byName, SupplierDirectory suppliers, HttpContext http, ReportPrinter printer, CancellationToken cancellationToken) =>
        {
            var report = Suppliers(await suppliers.GetAllAsync(), byName == true);
            var pdf = await printer.PrintAsync<SupplierListView>(report.ByName ? SupplierByNameTitle : SupplierByCodeTitle, Paper.A4Landscape, new() { ["Report"] = report },
                AccountClaims.DisplayNameOf(http.User), cancellationToken: cancellationToken);
            return ReportsRegistration.Pdf(http, pdf, report.ByName ? "รายชื่อผู้ขายตามชื่อ" : "รายชื่อผู้ขายตามรหัส");
        });
        return reports;
    }
}
