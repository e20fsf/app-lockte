using Lockte.Purch;
using Lockte.Web.Components.Pages.Purch;
using Lockte.Web.Reports;
using Lockte.Web.Reports.Purch;
using IncomingReport = Lockte.Web.Reports.Purch.IncomingReport;

namespace Lockte.Web.Tests;

/// <summary>แก้ไขวัตถุดิบครั้งที่ 4 (#508), without a database.</summary>
public sealed class PurchMat4Tests
{
    private static readonly DateOnly From = new(2026, 11, 1), To = new(2026, 11, 30);

    private static IncomingRow Row(string supplier)
        => new(new DateOnly(2026, 11, 12), "690993", "CA130", "กล่อง NO.5", 500m, "ใบ", 1, supplier, new DateOnly(2026, 11, 18), "L1", false, true, true, null);

    private static async Task<string> RenderAsync(IncomingReport report)
        => System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<IncomingRecordView>(new() { ["Report"] = report }));

    [Fact]
    public async Task The_record_of_every_supplier_has_a_supplier_column()
    {
        var html = await RenderAsync(new IncomingReport(From, To, null, [Row("บริษัท โปรเฟสชั่นแนล เซลล์ แอนด์ เซอร์วิส จำกัด")]));
        Assert.Contains("<th>ชื่อผู้ขาย</th>", html);
        Assert.Contains("<td>บริษัท โปรเฟสชั่นแนล เซลล์ แอนด์ เซอร์วิส จำกัด</td>", html);
        Assert.Contains("ชื่อผู้ขาย: ทั้งหมด", html);
    }

    [Fact]
    public async Task The_record_of_one_supplier_has_it_in_the_head_only()
    {
        var html = await RenderAsync(new IncomingReport(From, To, "ผู้ขาย ก", [Row("ผู้ขาย ก")]));
        Assert.DoesNotContain("<th>ชื่อผู้ขาย</th>", html);
        Assert.DoesNotContain("<td>ผู้ขาย ก</td>", html);
        Assert.Contains("ชื่อผู้ขาย: ผู้ขาย ก", html);
    }

    [Fact]
    public void Qa_shows_the_supplier_and_the_material_as_text()
    {
        Assert.Equal("SC-15  CHIUAN JYA TRADING CO.,LTD.", ReceiptQa.Shown("SC-15", "CHIUAN JYA TRADING CO.,LTD."));
        Assert.Equal("ชื่อบนเอกสาร", ReceiptQa.Shown(null, "ชื่อบนเอกสาร"));
        Assert.Equal("-", ReceiptQa.Shown(null, " "));
    }

    [Fact]
    public void The_group_choices_add_the_longer_letter_prefixes_under_each_saved_group()
        => Assert.Equal(["B", "C", "CA", "CH", "W"],
            Materials.GroupChoices(["B", "C", "W"], ["CH001", "ca341", "CA342", "C001", "B01", "XY1"]));

    [Fact]
    public void The_print_in_code_order_prints_the_group_chosen_or_every_group()
    {
        Assert.Equal("reports/purch/lists/materials?group=W", Materials.PrintByCodeHref("W"));
        Assert.Equal("พิมพ์รายชื่อตามรหัส W*", Materials.PrintByCodeLabel("W"));
        Assert.Equal("reports/purch/lists/materials", Materials.PrintByCodeHref(null));
        Assert.Equal("พิมพ์รายชื่อตามรหัส (ทุกกลุ่ม)", Materials.PrintByCodeLabel(""));
    }
}
