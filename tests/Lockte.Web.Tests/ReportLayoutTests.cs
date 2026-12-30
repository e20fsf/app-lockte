using System.Globalization;
using Lockte.Hr;
using Lockte.Web.Reports;
using Lockte.Web.Reports.Hr;

namespace Lockte.Web.Tests;

/// <summary>
/// แบบกลางระดับ B (#40) and the HTML of RPT-01, without Chromium: what the page carries before it becomes a PDF.
/// </summary>
public sealed class ReportLayoutTests
{
    private static readonly PrintStamp Stamp = new(new DateTimeOffset(2026, 10, 19, 14, 5, 0, TimeSpan.FromHours(7)), "สมหญิง ใจดี");

    private static DateOnly D(string iso) => DateOnly.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Fact] // หัว "บริษัท ล็อคเต้ จำกัด" + ชื่อเอกสาร + เลขเอกสารควบคุมขวาบน · ท้าย วันเวลาที่พิมพ์ + ผู้พิมพ์ / "หน้า x จาก y"
    public void Every_page_has_the_company_title_document_number_print_stamp_and_page_x_of_y()
    {
        var html = ReportHtml.Compose(new ReportDocument("ใบลางาน", Paper.A5Landscape, "WI-PE-004-1/2547 ฉบับที่ 5"), Stamp, "<p>เนื้อหา</p>");

        Assert.Contains("@page{size:A5 landscape", html);
        Assert.Contains("\"บริษัท ล็อคเต้ จำกัด\\A ใบลางาน\"", html);
        Assert.Contains("\"WI-PE-004-1/2547 ฉบับที่ 5\"", html);
        Assert.Contains("\"19 ตุลาคม 2569\"", html); // #408: the date in full, no time, no user
        Assert.DoesNotContain("พิมพ์เมื่อ", html);
        Assert.DoesNotContain("สมหญิง", html);
        Assert.Contains("\"หน้า \" counter(page) \" จาก \" counter(pages)", html);
        Assert.Contains("<p>เนื้อหา</p>", html);
        Assert.DoesNotContain("logo", html); // ระดับ B ไม่มีโลโก้
    }

    [Theory]
    [InlineData(Paper.A4Portrait, "A4 portrait")]
    [InlineData(Paper.A4Landscape, "A4 landscape")]
    [InlineData(Paper.A5Portrait, "A5 portrait")]
    [InlineData(Paper.A5Landscape, "A5 landscape")]
    public void The_page_size_follows_the_paper(Paper paper, string css)
        => Assert.Contains($"@page{{size:{css}", ReportHtml.Compose(new ReportDocument("x", paper), Stamp, ""));

    [Fact]
    public void Without_a_document_number_the_top_right_is_empty()
        => Assert.DoesNotContain("@top-right", ReportHtml.Compose(new ReportDocument("คำนวณเวลาทำงาน", Paper.A4Portrait), Stamp, ""));

    [Fact] // a title is typed in code but may carry quotes: it must not break out of the CSS string
    public void Text_in_the_margins_is_escaped()
    {
        var html = ReportHtml.Compose(new ReportDocument("a\"b</style><script>", Paper.A4Portrait), Stamp, "");

        Assert.Contains("a\\\"b\\3C /style\\3E \\3C script\\3E ", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "</style>"));
    }

    [Fact] // #408: a one-page sheet (ใบขออนุมัติทำงานล่วงเวลา) has neither the print date nor the page number
    public void A_sheet_without_a_footer_prints_neither_date_nor_page_number()
    {
        var html = ReportHtml.Compose(new ReportDocument("x", Paper.A5Portrait, Footer: false), Stamp, "");

        Assert.DoesNotContain("@bottom-left", html);
        Assert.DoesNotContain("@bottom-right", html);
        Assert.DoesNotContain("19 ตุลาคม 2569", html);
    }

    [Fact] // แผนการสอบเทียบ as the legacy printed it: the document number on the level of the title line, not at the top of the page
    public void The_document_number_can_sit_beside_the_title()
    {
        string TopRight(bool beside) => ReportHtml.Compose(new ReportDocument("แผนการสอบเทียบ", Paper.A4Landscape, "PC-QA009-2/2547 ฉบับที่ 2", NumberBesideTitle: beside), Stamp, "")
            .Split("@top-right")[1].Split('}')[0];

        Assert.Contains("vertical-align:bottom", TopRight(true));
        Assert.Contains("vertical-align:top", TopRight(false));
    }

    [Fact] // #411: the Access layout of the leave reports — the date at the top left, "หน้า x จาก y" at the top right, nothing in the footer
    public void The_date_at_top_layout_has_date_top_left_and_page_top_right()
    {
        var html = ReportHtml.Compose(new ReportDocument("x", Paper.A4Landscape, DateAtTop: true), Stamp, "");

        Assert.Contains("@top-left{content:\"19 ตุลาคม 2569\"", html);
        Assert.Contains("@top-right{content:\"หน้า \" counter(page) \" จาก \" counter(pages)", html);
        Assert.DoesNotContain("@bottom-left", html);
        Assert.DoesNotContain("@bottom-right", html);
    }

    [Theory] // #408: "5 พฤศจิกายน 2569" — day without a leading zero, full month name, พ.ศ.
    [InlineData(2026, 11, 5, "5 พฤศจิกายน 2569")]
    [InlineData(2027, 1, 31, "31 มกราคม 2570")]
    public void The_footer_date_is_the_full_thai_date(int y, int m, int d, string expected)
        => Assert.Equal(expected, ReportHtml.PrintDate(new DateTimeOffset(y, m, d, 9, 30, 0, TimeSpan.FromHours(7))));

    [Fact] // #408: the word รวม of a total row is bold; the first row has room above it so a tone mark over an upper vowel clears the header rule
    public void Total_labels_are_bold_and_the_first_row_clears_the_header_rule()
    {
        var html = ReportHtml.Compose(new ReportDocument("x", Paper.A4Portrait), Stamp, "");

        Assert.Contains(".total td:not(.num),.lbl{font-weight:bold}", html);
        Assert.Contains("tbody tr:first-child td{padding-top:4pt}", html);
    }

    [Fact] // ตารางกว้างเกิน → ย่อพอดีหน้า; ข้อความหนึ่งรายการอยู่บรรทัดเดียว
    public void Wide_tables_shrink_to_the_page_and_cells_stay_on_one_line()
    {
        var html = ReportHtml.Compose(new ReportDocument("x", Paper.A4Portrait), Stamp, "");

        Assert.Contains("td{padding:0 4pt;vertical-align:top;white-space:nowrap}", html); // one item, one line (#395)
        Assert.Contains(ReportHtml.FitToPageScript, html);
    }

    [Theory] // ชื่อเดือนในหัวคำนวณจากช่วงวันที่ (D-5)
    [InlineData("2026-10-01", "2026-10-31", "ตุลาคม 2569")]
    [InlineData("2026-10-12", "2026-11-11", "ตุลาคม–พฤศจิกายน 2569")]
    [InlineData("2026-12-27", "2027-01-11", "ธันวาคม 2569–มกราคม 2570")]
    public void The_month_title_comes_from_the_dates(string from, string to, string title)
        => Assert.Equal(title, ReportText.MonthTitle(D(from), D(to)));

    private static TimeReport Rpt01(params EmployeeTimeTotal[] lines)
        => new(new PayPeriodDto(1, D("2026-08-27"), D("2026-09-11"), D("2026-09-16"), PayPeriodStep.TimeCalculated, null, null, []),
            WeeklyHolidays: 2, PublicHolidays: 1, FirstPublicHoliday: D("2026-09-01"), lines);

    private static EmployeeTimeTotal Line(string code, double normal) => new(1, code, "นาย ทดสอบ " + code, normal, 1, 0, 17.0 / 3, 8, 2, 4, 1.5, 1, 2, 0);

    [Fact] // RPT-01: หัว ตั้งแต่–ถึง วันอาทิตย์ วันหยุด วันทำงาน รวมทั้งหมด · ทศนิยม 2 ทุกช่อง · ท้าย "รวม n คน"
    public async Task The_time_report_shows_the_period_header_lines_with_two_decimals_and_the_head_count()
    {
        var html = await ReportBody.RenderAsync<TimeReportView>(new() { [nameof(TimeReportView.Report)] = Rpt01(Line("A001", 13.9375), Line("A002", 0.9375)) });

        Assert.Contains("ตั้งแต่วันที่ 27/8/2569 ถึงวันที่ 11/9/2569", html);
        Assert.Contains("วันอาทิตย์ 2 วัน", html);
        Assert.Contains("วันหยุด 1 วัน", html);
        Assert.Contains("วันทำงาน 13 วัน", html);
        Assert.Contains("รวมทั้งหมด 16 วัน", html);
        Assert.Contains(">13.94<", html);
        Assert.Contains(">0.94<", html);
        Assert.Contains(">5.67<", html);
        Assert.Contains("รวม 2 คน", html);
        Assert.True(html.IndexOf("A001", StringComparison.Ordinal) < html.IndexOf("A002", StringComparison.Ordinal));
    }

    private static readonly PayPeriodDto Paid = new(1, D("2026-08-27"), D("2026-09-11"), D("2026-09-16"), PayPeriodStep.PayCalculated, null, null, []);

    private static PayLine PayLine(string code, decimal payNormal, decimal payOvertime)
        => new(new EmployeePay(1, code, "นาย ทดสอบ " + code, 400, 13.9375, 1, 17.0 / 3, 10, payNormal, payOvertime, 0, 0, 2, OvertimeParts.None), 1, "ไดคาสท์");

    [Fact] // RPT-02: หัว "ค่าแรงงวดวันที่ TO แผนก …" · อัตรา/วัน ทศนิยม 2 · เงินเต็มบาทมีคั่นหลักพัน · ท้าย รวม n คน + ผลรวม
    public async Task The_pay_report_shows_the_lines_and_their_totals()
    {
        var report = new PayReport(Paid, "ไดคาสท์", [PayLine("A001", 5600, 263), PayLine("A002", 7500, 1000)]);

        var html = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<PayReportView>(new() { [nameof(PayReportView.Report)] = report }));

        Assert.Contains("ค่าแรงงวดวันที่ 11/9/2569", html);
        Assert.Contains("แผนก ไดคาสท์", html);
        Assert.Contains(">400.00<", html);
        Assert.Contains(">13.94<", html);
        Assert.Contains(">5,863<", html);
        Assert.Contains("รวม 2 คน", html);
        Assert.Contains(">13,100<", html); // ΣPAY_W
        Assert.Contains(">14,363<", html); // Σยอดรวม
        Assert.Contains("ผู้รับเงิน", html);
        Assert.Equal("", PayReportView.Title); // UAT-30: no "ค่าแรง" title under the company name
    }

    [Fact] // UAT-30: the page header of a report without a title is the company alone, no empty second line
    public void A_report_without_a_title_has_only_the_company_in_its_header()
    {
        var html = ReportHtml.Compose(new ReportDocument("", Paper.A4Portrait), new PrintStamp(DateTimeOffset.Now, "x"), "<p>x</p>");

        // The empty title still leaves a line break after the company (\\A), with no text after it.
        Assert.Matches("content:\"" + ReportHtml.Company + @"(\\A )?"";", html);
    }

    [Fact] // SCR-41 "*"
    public async Task The_pay_report_of_all_departments_says_so()
        => Assert.Contains("แผนก " + PayReportView.AllDepartments,
            System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<PayReportView>(new() { [nameof(PayReportView.Report)] = new PayReport(Paid, null, []) })));

    [Fact] // RPT-03: หัววันอาทิตย์/วันหยุด/วันทำงาน/รวม/คิดค่าแรง · %OT ทศนิยม 2 · แถวรวม · ลงนาม 4 ช่อง
    public async Task The_pay_summary_shows_each_department_the_totals_and_the_signatures()
    {
        var report = new PaySummaryReport(Paid, 2, 1, [new DepartmentPayTotal("ไดคาสท์", 12, 77463, 2480, 0), new DepartmentPayTotal("ซ่อมบำรุง", 1, 13228, 0, 0)]);

        var html = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<PaySummaryView>(new() { [nameof(PaySummaryView.Report)] = report }));

        Assert.Contains("วันที่จ่าย 16/9/2569", html);
        Assert.Contains("วันทำงาน 13 วัน", html);
        Assert.Contains("คิดค่าแรง 14 วัน", html);
        Assert.Contains(">79,943<", html);
        Assert.Contains(">3.20<", html);
        Assert.Contains(">0.00<", html);
        Assert.Contains(">93,171<", html); // รวมทั้งหมด
        foreach (var sign in new[] { "บุคคล", "ผู้จัดการโรงงาน", "สมุห์บัญชี", "กรรมการผู้จัดการ" }) Assert.Contains(sign + " ....", html); // UAT-30: the line follows its label
        foreach (var head in new[] { "แผนก", "จำนวนพนักงาน", "ค่าแรง", "ค่าล่วงเวลา", "รวม", "%ค่าล่วงเวลา" }) Assert.Contains(">" + head + "<", html);
        Assert.DoesNotContain(">ลำดับ<", html);
    }

    [Fact] // RPT-58: ชื่อ "ค่าแรงพนักงานทำงานลูกค้า" & ชื่อลูกค้า · หัววันหยุด · รวม = ค่าแรง + OT + HOT · ไม่มี %OT · ลงนาม 5 ช่อง
    public async Task The_contract_labor_summary_shows_each_department_the_totals_and_the_five_signatures()
    {
        var report = new ContractLaborReport(D("2026-08-27"), D("2026-09-11"), "Y", "ลูกค้าสมมุติ", 2, 1,
            [new DepartmentPayTotal("ตกแต่ง", 3, 4800, 450, 30), new DepartmentPayTotal("ไดคาสท์", 1, 1200, 0, 0)], []);

        var html = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<ContractLaborView>(new() { [nameof(ContractLaborView.Report)] = report }));

        Assert.Equal("ค่าแรงพนักงานทำงานลูกค้าลูกค้าสมมุติ", ContractLaborView.TitleOf(report));
        Assert.Contains("ตั้งแต่วันที่ 27/8/2569", html);
        Assert.DoesNotContain("วันที่จ่าย", html);
        Assert.Contains("วันทำงาน 13 วัน", html);
        Assert.Contains("คิดค่าแรง 14 วัน", html);
        Assert.Contains(">5,280<", html); // ตกแต่ง 4,800 + 450 + 30
        Assert.Contains(">6,480<", html); // รวมทั้งหมด
        Assert.Equal(6, html.Split("</th>").Length - 1); // ลำดับ แผนก จำนวนพนักงาน ค่าแรง ค่าล่วงเวลา รวม
        foreach (var sign in new[] { "บุคคล", "ผู้จัดการโรงงาน", "สมุห์บัญชี", "ผู้ช่วยกรรมการผู้จัดการ", "กรรมการผู้จัดการ" }) Assert.Contains(sign, html);
    }

    [Fact] // D-6: ไม่มีข้อมูล → "ไม่มีข้อมูล" แทนแถวว่าง
    public async Task An_empty_report_says_there_is_no_data()
    {
        var html = await ReportBody.RenderAsync<TimeReportView>(new() { [nameof(TimeReportView.Report)] = Rpt01() });

        Assert.Contains("ไม่มีข้อมูล", html);
        Assert.DoesNotContain("รวม 0 คน", html);
    }

    [Fact] // UAT-35: the pay report's and the pay summary's page header (company) and period line are bigger than the standard
    public async Task The_pay_reports_have_a_bigger_header_and_period_line()
    {
        Assert.True(PayReportView.HeaderPt > ReportHtml.TitleSizePt);
        Assert.True(PaySummaryView.HeaderPt > ReportHtml.TitleSizePt);
        Assert.True(PayReportView.PeriodLinePt > 14);

        var doc = ReportHtml.Compose(new ReportDocument("", Paper.A4Portrait, HeaderPt: PayReportView.HeaderPt), new PrintStamp(DateTimeOffset.Now, "x"), "<p>x</p>");
        Assert.Contains($"font-size:{PayReportView.HeaderPt}pt;font-weight:bold", doc);
        var standard = ReportHtml.Compose(new ReportDocument("", Paper.A4Portrait), new PrintStamp(DateTimeOffset.Now, "x"), "<p>x</p>");
        Assert.Contains($"font-size:{ReportHtml.TitleSizePt}pt;font-weight:bold", standard);

        var html = await ReportBody.RenderAsync<PayReportView>(new() { [nameof(PayReportView.Report)] = new PayReport(Paid, null, []) });
        Assert.Contains($"style=\"font-size:{PayReportView.PeriodLinePt}pt\"", html);
    }

    [Fact] // UAT-35: the pay summary's text is 15 pt overall (it was 12)
    public async Task The_pay_summary_text_is_bigger()
    {
        var html = await ReportBody.RenderAsync<PaySummaryView>(new()
        {
            [nameof(PaySummaryView.Report)] = new PaySummaryReport(Paid, 2, 1, [new DepartmentPayTotal("ไดคาสท์", 12, 77463, 2480, 0)]),
        });

        Assert.DoesNotContain("font-size: 12pt", html);
        Assert.Contains("font-size: 15pt", html);
    }

    [Fact] // UAT-40: the pay summary's period line sits right under the title "ค่าแรงพนักงาน" — the body no longer starts 7 mm lower
    public async Task The_pay_summary_period_line_sits_right_under_the_title()
    {
        var html = await ReportBody.RenderAsync<PaySummaryView>(new()
        {
            [nameof(PaySummaryView.Report)] = new PaySummaryReport(Paid, 2, 1, [new DepartmentPayTotal("ไดคาสท์", 12, 77463, 2480, 0)]),
        });

        Assert.Contains(".ps { margin-top: 0;", html);
        Assert.DoesNotContain("margin-top: 7mm", html);
    }

    [Fact] // UAT-35: step 3 of ปิดงวดค่าแรง — พิมพ์ค่าแรง sits right next to the แผนก choice (the choice no longer grows to fill the row)
    public void The_pay_print_button_sits_next_to_the_department_choice()
    {
        var repo = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(repo.FullName, "Lockte.slnx"))) repo = repo.Parent!;
        var page = File.ReadAllText(Path.Combine(repo.FullName, "src", "Lockte.Web", "Components", "Pages", "Hr", "PayPeriods.razor"));

        Assert.Contains("Label=\"แผนก\" Style=\"flex:0 0 16rem\"", page);
        Assert.Contains("departments.Where(x => x.IsActive)", page); // retired แผนก (#412) are not in the choice
    }

    [Fact] // UAT-35: the month-end summary's double rule closes the table right under รวมทั้งหมด
    public async Task The_month_end_summary_closes_under_its_total_row()
    {
        var html = await ReportBody.RenderAsync<MonthEndSummaryView>(new()
        {
            [nameof(MonthEndSummaryView.Report)] = new MonthEndPaySummary(D("2026-08-27"), D("2026-09-26"), [new MonthEndDepartmentTotal("ไดคาสท์", 3, 1000m, 1000m)]),
        });

        Assert.Contains("td.end { padding: 0; font-size: 0; line-height: 0;", html);
    }
}
