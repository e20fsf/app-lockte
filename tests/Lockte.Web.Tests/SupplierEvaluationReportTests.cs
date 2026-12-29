using Lockte.Purch;
using Lockte.Web.Reports;
using Lockte.Web.Reports.Purch;

namespace Lockte.Web.Tests;

/// <summary>RPT-07 (#254) without a database: the form shows the counts, points, percentage and grade it is given (AC-22, AC-23).</summary>
public sealed class SupplierEvaluationViewTests
{
    private static readonly PurchSettingsDto Settings = new(0.07m, 5000m, null, ["sp"], 80m, 70m, 60m, [], null);

    private static SupplierDto Supplier(bool certificate) => new(1, "DC-31", "บริษัท ผู้ขายทดสอบ จำกัด", "99 ถนนทดสอบ", "เขตทดสอบ", "02-111-1111", null, null, null, 30, true, "อลูมิเนียม",
        "ผลิต (manufacturing)", certificate, true, []);

    private static SupplierEvaluationPrint Print(SupplierCounts counts, bool certificate, int p1, int p2)
        => new(new DateOnly(2026, 10, 29), 3, new DateOnly(2026, 7, 1), new DateOnly(2026, 9, 30), Supplier(certificate), counts, p1, p2,
            SupplierScore.Calculate(counts, certificate, p1, p2, Settings));

    /// <summary>The words as read off the page: no tags, one space between them.</summary>
    private static string Text(string html)
    {
        var body = System.Text.RegularExpressions.Regex.Replace(html, "<style>.*?</style>", " ", System.Text.RegularExpressions.RegexOptions.Singleline);
        body = System.Text.RegularExpressions.Regex.Replace(body, "<[^>]+>", " ").Replace('\u2003', ' ');
        return System.Text.RegularExpressions.Regex.Replace(body, @"\s+", " ");
    }

    private static async Task<string> RenderAsync(SupplierEvaluationPrint? print)
        => System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<SupplierEvaluationView>(new() { [nameof(SupplierEvaluationView.Report)] = print }));

    [Fact]
    public void The_footer_without_the_print_date_keeps_the_page_number()
    {
        var at = new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.FromHours(7));
        var html = ReportHtml.Compose(new ReportDocument("ทดสอบ", Paper.A4Portrait, PrintDate: false), new PrintStamp(at, "t"), "");
        Assert.DoesNotContain("29 ธันวาคม 2569", html);
        Assert.Contains("@bottom-right", html);
        Assert.Contains("29 ธันวาคม 2569", ReportHtml.Compose(new ReportDocument("ทดสอบ", Paper.A4Portrait), new PrintStamp(at, "t"), ""));
    }

    [Fact] // AC-22
    public async Task Two_failures_and_no_certificate_print_15_points_60_percent_grade_C()
    {
        var html = Text(await RenderAsync(Print(new SupplierCounts(3, 2, 0, 4, 5, 0), false, 3, 3)));
        Assert.Contains("มีใบ (NCR) 2 ใบ คะแนนเต็ม 5 ได้ 3 คะแนน", html);
        Assert.Contains("ได้ 1 คะแนน", html); // no certificate
        Assert.Contains("15 คะแนน", html);
        Assert.Contains("คิดเป็นเปอร์เซ็นต์ 60.00", html);
        Assert.Contains("ระมัดระวังในการสั่งซื้อ,สั่งซื้อเท่าที่จำเป็น ได้เกรด C", html);
        Assert.Contains("บางครั้ง คะแนนเต็ม 5 ได้ 3 คะแนน", html);
        Assert.Contains("DC-31", html);
    }

    [Fact] // แก้ไขวัตถุดิบ "แก้ไขครั้งที่ 4": the layout of the company's paper form
    public async Task The_form_has_the_headings_of_the_paper_form_and_the_three_sign_boxes()
    {
        var html = Text(await RenderAsync(Print(new SupplierCounts(5, 0, 5, 0, 4, 1), true, 5, 5)));
        foreach (var heading in new[]
        {
            "รหัสผู้จำหน่ายปัจจัยการผลิต", "ชื่อผู้จำหน่ายปัจจัยการผลิต", "ระบบคุณภาพ", "รายละเอียดการประเมิน", "ผลการประเมิน",
            "(ดูจากใบ Certificate ที่แนบมาพร้อมสินค้า)", "(ดูจากบันทึกการรับของ)", "คะแนนที่ได้รับรวมทั้งหมด (คะแนนเต็ม 25)",
            "Comments : Prepared by Reviewed by Approved by", "คะแนน 80 % ขึ้นไป ได้เกรด A (ผู้ขายชั้นดี)", "คะแนน 55-59 % ได้เกรด D",
        }) Assert.Contains(heading, html);
    }

    [Fact] // AC-23 and BR-050 #1
    public async Task Twenty_points_is_80_percent_and_the_late_count_is_printed()
    {
        var html = Text(await RenderAsync(Print(new SupplierCounts(5, 0, 5, 0, 4, 1), true, 5, 5)));
        Assert.Contains("ล้าช้า 1 ครั้ง คะแนนเต็ม 5 ได้ 4 คะแนน", html);
        Assert.Contains("24 คะแนน", html);
        Assert.Contains("คิดเป็นเปอร์เซ็นต์ 96.00", html);
        Assert.Contains("ผู้ขายชั้นดี ได้เกรด A", html);
        Assert.Contains("ดีมาก คะแนนเต็ม 5 ได้ 5 คะแนน", html);
    }

    [Fact]
    public async Task A_supplier_with_nothing_counted_prints_no_data()
        => Assert.Contains("ไม่มีข้อมูล", await RenderAsync(null));
}
