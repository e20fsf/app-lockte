using Lockte.Purch;
using Lockte.Web.Reports;
using Lockte.Web.Reports.Purch;

namespace Lockte.Web.Tests;

/// <summary>ทะเบียนผู้ขาย RPT-32 และหนังสือแสดงความมุ่งมั่น RPT-33 (#264) without a database.</summary>
public sealed class SupplierDocumentReportTests
{
    private static SupplierDto Supplier(string code, string name, bool production)
        => new(code.GetHashCode(), code, name, "ที่อยู่ 1", "ที่อยู่ 2", "02-000", null, "02-111", "ผู้ติดต่อ", 30, true, "ลวด", null, false, production, []);

    [Fact]
    public void Only_the_suppliers_used_in_production_are_in_the_register_by_code()
    {
        var report = SupplierDocumentReports.Approved([Supplier("S2", "ผู้ขาย ข", true), Supplier("S1", "ผู้ขาย ก", false), Supplier("S0", "ผู้ขาย ค", true)]);
        Assert.Equal(["S0", "S2"], report.Rows.Select(r => r.Code));
    }

    [Fact]
    public async Task The_register_and_the_letter_print_what_the_form_says()
    {
        var html = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<ApprovedSupplierView>(new() { ["Report"] = SupplierDocumentReports.Approved([Supplier("S1", "ผู้ขายทดสอบ", true)]) }));
        Assert.Contains("ผู้ขายทดสอบ", html);
        Assert.Contains("02-111", html);
        Assert.Contains("ไม่มีข้อมูล", await ReportBody.RenderAsync<ApprovedSupplierView>(new() { ["Report"] = SupplierDocumentReports.Approved([]) }));

        var letter = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<SupplierCommitmentView>(new() { ["Report"] = new SupplierCommitmentLetter("ผู้ขายทดสอบ", new DateOnly(2026, 10, 19)) }));
        Assert.Contains("วันที่ 19 ตุลาคม 2569", letter);
        Assert.Equal(3, letter.Split("ผู้ขายทดสอบ").Length - 1); // under the title, in the line of the contract party and under the place to sign
        Assert.Contains("มรท. 8001", letter);
        Assert.Contains("ซึ่งเป็นบริษัทคู่สัญญากับ", letter);
        Assert.Contains("ออกให้แก่ บริษัท ล็อคเต้ จำกัด", letter);
    }
    [Fact]
    public async Task The_letter_to_the_supplier_carries_the_company_letterhead_when_one_is_set()
    {
        var letter = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<SupplierCommitmentView>(new()
        {
            ["Report"] = new SupplierCommitmentLetter("ผู้ขายทดสอบ", new DateOnly(2026, 10, 19), "99 ถนนทดสอบ โทร. 000-0000", "99 Test Road Tel. 000-0000"),
        }));
        Assert.Contains("99 ถนนทดสอบ โทร. 000-0000", letter);
        Assert.Contains("99 Test Road Tel. 000-0000", letter);
        // the page head is then the company line alone, so the title opens the body under the address
        Assert.True(letter.IndexOf("99 Test Road", StringComparison.Ordinal) < letter.IndexOf(SupplierDocumentReports.CommitmentTitle, StringComparison.Ordinal));

        var plain = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<SupplierCommitmentView>(new() { ["Report"] = new SupplierCommitmentLetter("ผู้ขายทดสอบ", new DateOnly(2026, 10, 19)) }));
        Assert.DoesNotContain(SupplierDocumentReports.CommitmentTitle, plain); // no letterhead: the title stays in the page head, printed once
    }

    [Fact]
    public void A_long_letterhead_line_gets_a_smaller_font_and_a_short_one_keeps_its_size()
    {
        Assert.Equal(11.9, LetterheadFit.FontPt("97 Soi Silom 9", 186));
        var thai = LetterheadFit.FontPt("97 ซอยสีลม 9 ถนนสีลม แขวงสีลม เขตบางรัก กรุงเทพฯ 10500 โทร. (02) 233-6002-3 แฟกซ์ (02) 237-7319 (โรงงาน) โทร. (02) 420-4554, 810-2282 แฟกซ์ (02) 810-2283", 186);
        Assert.InRange(thai, 6, 11.8);
        Assert.Equal(11.9, LetterheadFit.FontPt(null, 186));
    }
}
