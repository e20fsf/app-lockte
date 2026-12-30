using Lockte.Prod;
using Lockte.Sales;
using Lockte.Web.Reports;
using Lockte.Web.Reports.Order;
using Microsoft.AspNetCore.Components;

namespace Lockte.Web.Tests;

/// <summary>
/// เอกสาร ISO การส่งของ (#136): ใบรายงานการส่งสินค้า (RPT-07), รายงานการตรวจสอบสินค้าที่จัดส่งให้ลูกค้า and รายงานส่งผู้จัดการโรงงาน (RPT-08). The rows come
/// from the module, the totals from the report builders, the views only lay them out. Fictional data only. Every test uses dates of its own year, because the
/// tests of this collection share a database and the reports are by date range.
/// </summary>
[Collection(LocalDbCollection.Name)]
public sealed class DeliveryReportTests(LocalDbFixture db)
{
    private static int year = 2200;

    private static string TerritoryCode() => TestCodes.Territory();

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    /// <summary>A month nobody else's test delivers in: the range of a report is the whole month.</summary>
    private static DateOnly NewMonth() => new(Interlocked.Increment(ref year), 3, 1);

    private async Task<T> AsAsync<T>(Func<TestScope, Task<T>> action)
    {
        await using var scope = db.Scope("store1");
        return await action(scope);
    }

    private async Task<int> SavedAsync(Task<Lockte.SharedKernel.ServiceResult> save)
    {
        var result = await save;
        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        return result.Id!.Value;
    }

    private static async Task<string> HtmlAsync<TView>(object report) where TView : IComponent
        => System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<TView>(new() { ["Report"] = report }));

    private sealed record Setup(int Territory, string TerritoryCode, int Customer, string CustomerCode, int Contract, string ContractCode, int Product);

    private async Task<Setup> NewSetupAsync()
    {
        var code = TerritoryCode();
        var territory = await AsAsync(s => SavedAsync(s.Get<SalesTerritoryRegistry>().SaveAsync(new SalesTerritoryInput(null, code, "เขตส่งของรายงาน", null, null))));
        var customerCode = Unique("92-");
        var contractCode = Unique("40-");
        var customer = await AsAsync(s => SavedAsync(s.Get<CustomerRegistry>().SaveAsync(new CustomerInput(null, customerCode, "ลูกค้าส่งของ ก", null, SalesTerritoryId: territory))));
        var contract = await AsAsync(s => SavedAsync(s.Get<CustomerRegistry>().SaveAsync(new CustomerInput(null, contractCode, "ลูกค้ารับจ้าง ข", null, SalesTerritoryId: territory))));
        var product = await AsAsync(s => SavedAsync(s.Get<ProductRegistry>().SaveAsync(new ProductInput(null, Unique("ZV"), "สินค้าส่งของ", null, Unit: "คู่"))));
        return new Setup(territory, code, customer, customerCode, contract, contractCode, product);
    }

    private async Task<string> OrderAsync(Setup f, string number, int customer, DateOnly orderDate, DateOnly due, params SalesOrderLineInput[] lines)
    {
        var saved = await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(number, orderDate, customer, null, f.Territory, due, "30", null, lines), OrderEntryMode.Print));
        Assert.True(saved.Succeeded, string.Join(" ", saved.Errors));
        return number;
    }

    private static SalesOrderLineInput L(int product, decimal quantity, decimal price) => new(product, quantity, price);

    /// <summary>Types the delivery on each line of the order (quantity, date, invoice, boxes) and saves, as SCR-08.</summary>
    private async Task DeliverAsync(string number, DateOnly date, string invoice, decimal quantity, decimal? boxes, int line = 1)
    {
        var lines = await AsAsync(s => s.Get<SalesDeliveryDirectory>().GetLinesAsync(number));
        var target = lines.Single(l => l.LineNo == line);
        await AsAsync(s => SavedAsync(s.Get<SalesDeliveryRegistry>().SetPendingAsync(target.LineId, target.RowVersion, new PendingDeliveryInput(date, invoice, line, quantity, null, boxes))));
        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());
    }

    // ---------- RPT-05 ----------

    [Fact] // the backorder with the due date, the whole order number (D-1) and the territory; the unit on every line
    public async Task The_delivery_schedule_lists_the_backorder_with_its_due_date()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var number = await OrderAsync(f, $"{f.TerritoryCode}-70-0001", f.Customer, month, month.AddDays(7), L(f.Product, 100, 10m), L(f.Product, 20, 10m));

        var report = await AsAsync(s => DeliveryReports.ScheduleAsync(s.Get<SalesOrderReportDirectory>()));

        var mine = report.Lines.Where(l => l.OrderNo == number).ToList();
        Assert.Equal([1, 2], mine.Select(l => l.LineNo));
        Assert.All(mine, l => Assert.Equal(month.AddDays(7), l.DeliveryDue));
        var html = await HtmlAsync<DeliveryScheduleView>(new BackorderListReport(report.Heading, null, mine, true));
        Assert.Contains(number, html); // whole, not cut
        Assert.Contains(ReportText.Date(month.AddDays(7)), html);
        Assert.Contains("กำหนดส่ง", html);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(html, "คู่").Count); // the unit on both lines and on the total
    }

    // ---------- RPT-07 ----------

    [Fact] // groups by customer, then date and invoice; ที่ starts at 1 at every invoice; totals of a group and of all
    public async Task The_delivery_report_groups_by_customer_and_totals_amount_boxes_invoices_and_orders()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var first = await OrderAsync(f, $"{f.TerritoryCode}-70-0001", f.Customer, month, month.AddDays(10), L(f.Product, 100, 10m), L(f.Product, 50, 20m));
        var second = await OrderAsync(f, $"{f.TerritoryCode}-70-0002", f.Customer, month, month.AddDays(10), L(f.Product, 30, 10m));
        var contract = await OrderAsync(f, $"{f.TerritoryCode}-70-0003", f.Contract, month, month.AddDays(10), L(f.Product, 400, 2m));
        await DeliverAsync(first, month.AddDays(5), "0100001", 100, 4, line: 1);
        await DeliverAsync(first, month.AddDays(5), "0100001", 50, 2, line: 2);
        await DeliverAsync(second, month.AddDays(6), "0100002", 30, 1);
        await DeliverAsync(contract, month.AddDays(6), "0100003", 400, null);

        var report = await AsAsync(s => DeliveryReports.DeliveryAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        Assert.Equal(new[] { f.CustomerCode, f.ContractCode }.Order(), report.Customers.Select(c => c.CustomerCode));
        var group = report.Customers.Single(c => c.CustomerCode == f.CustomerCode);
        Assert.Equal((3, 2300m, 7m), (group.Rows.Count, group.Amount, group.Boxes));
        Assert.Equal((4, 3100m, 7m, 3, 3), (report.Rows, report.Amount, report.Boxes, report.Invoices, report.Orders));

        var html = await HtmlAsync<DeliveryReportView>(report);
        Assert.Matches("<td><b>รวม</b></td>\\s*<td colspan=\"3\">3 รายการ</td>", html);
        Assert.Contains("รวมทั้งหมด", html);
        Assert.Contains("บิล 3 ใบ", html);
        Assert.Contains("SALE ORDER 3 ใบ", html);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(html, f.CustomerCode).Count); // the head of the group, once
    }

    [Fact] // UAT-46: the columns of รายงานส่งออก2; the date on every row; ที่ = the line of the bill; the box count a bill repeats on its lines counts once
    public async Task The_delivery_report_has_the_access_columns_and_counts_a_bills_boxes_once()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var order = await OrderAsync(f, $"{f.TerritoryCode}-70-0001", f.Customer, month, month.AddDays(10), L(f.Product, 100, 10m), L(f.Product, 50, 20m), L(f.Product, 30, 5m));
        var other = await OrderAsync(f, $"{f.TerritoryCode}-70-0002", f.Customer, month, month.AddDays(10), L(f.Product, 20, 10m));
        foreach (var line in new[] { 1, 2, 3 }) await DeliverAsync(order, month.AddDays(5), "0200001", line switch { 1 => 100, 2 => 50, _ => 30 }, 2, line);
        await DeliverAsync(other, month.AddDays(7), "0200002", 20, 1);

        var report = await AsAsync(s => DeliveryReports.DeliveryAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        var group = Assert.Single(report.Customers);
        Assert.Equal((4, 3m), (group.Rows.Count, group.Boxes)); // 2 (repeated on the 3 lines of bill 0200001) + 1
        Assert.Equal(3m, report.Boxes);
        var html = await HtmlAsync<DeliveryReportView>(report);
        foreach (var head in new[] { "<th>รหัส</th><th>ชื่อลูกค้า</th><th>วันที่ส่ง</th><th></th><th>รหัส</th>", "ชื่อสินค้า", "จำนวน</th>", "ราคา", "จำนวนเงิน", "ใบORDER", "เลขที่บิล", "LOT NO.", "กล่อง" })
            Assert.Contains(head, html);
        Assert.Contains("แผนก", html);
        Assert.Contains("สโตร์", html);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(html, System.Text.RegularExpressions.Regex.Escape(ReportText.Date(month.AddDays(5)))).Count);
        Assert.Contains("<td class=\"num u\">3</td>", html); // ที่ of the third line of the bill
        Assert.Contains(">4 รายการ<", html);
    }

    [Fact] // แก้ไข 15/12/2569 (รายงานส่งออก2.pdf): the แผนก line with the document number in the head that repeats on every page; the table framed; a line above
           // every customer; the last row of a customer underlined; รวมทั้งหมด over a double line
    public async Task The_delivery_report_is_laid_out_as_the_access_pdf()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var order = await OrderAsync(f, $"{f.TerritoryCode}-72-0001", f.Customer, month, month.AddDays(10), L(f.Product, 10, 2m), L(f.Product, 20, 3m));
        await DeliverAsync(order, month.AddDays(6), "0100010", 10, 1, line: 1);
        await DeliverAsync(order, month.AddDays(6), "0100010", 20, 1, line: 2);
        var report = await AsAsync(s => DeliveryReports.DeliveryAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        var html = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<DeliveryReportView>(new() { ["Report"] = report, ["DocumentNumber"] = "WI-ST005-1/2551 ฉบับที่2" }));

        var head = html[html.IndexOf("<thead>", StringComparison.Ordinal)..html.IndexOf("</thead>", StringComparison.Ordinal)];
        Assert.Contains("<tr class=\"hd\">", head);
        Assert.Contains("<b>แผนก</b><span class=\"dots\">สโตร์</span>", head);
        Assert.Contains($"<b>ตั้งแต่วันที่</b>{ReportText.Date(month)}", head);
        Assert.Contains("WI-ST005-1/2551 ฉบับที่2", head);
        Assert.Contains("<table class=\"dr\">", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "<tr class=\"cust\">"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "<tr class=\"last\">"));
        Assert.Contains("<tr class=\"grand\">", html);
        Assert.Contains("border-bottom: 3pt double", html);
    }

    [Fact] // UAT-46 / แก้ไข 16/12/2569: the sign line ผู้รายงาน / หัวหน้าแผนก / ผู้จัดการฝ่าย in the footer of every page (bold, between the date and the page number), not in the body
    public async Task The_sign_line_is_in_the_footer_of_every_page()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var order = await OrderAsync(f, $"{f.TerritoryCode}-71-0001", f.Customer, month, month.AddDays(10), L(f.Product, 10, 2m));
        await DeliverAsync(order, month.AddDays(6), "0100009", 10, 1);
        var report = await AsAsync(s => DeliveryReports.DeliveryAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        var body = await HtmlAsync<DeliveryReportView>(report);
        var page = ReportHtml.Compose(new ReportDocument(DeliveryReports.DeliveryTitle, Paper.A4Landscape, FooterCenter: DeliveryReports.DeliverySignLine),
            new PrintStamp(DateTimeOffset.Now, "ทดสอบ"), body);

        Assert.DoesNotContain("ผู้รายงาน", body);
        Assert.Contains("@bottom-center{content:\"ผู้รายงาน", page);
        Assert.Contains("font-weight:bold;vertical-align:top", page[page.IndexOf("@bottom-center", StringComparison.Ordinal)..]);
    }

    [Fact] // a customer of code 40… is shown the pieces and "ชิ้น" in the box column; Σกล่อง counts real boxes only
    public async Task A_customer_of_code_40_is_shown_pieces_instead_of_boxes()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var contract = await OrderAsync(f, $"{f.TerritoryCode}-70-0001", f.Contract, month, month.AddDays(10), L(f.Product, 400, 2m));
        await DeliverAsync(contract, month.AddDays(6), "0100003", 400, null);

        var report = await AsAsync(s => DeliveryReports.DeliveryAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        Assert.True(DeliveryReports.ShowsPieces(f.ContractCode));
        Assert.False(DeliveryReports.ShowsPieces(f.CustomerCode));
        Assert.Contains("400 ชิ้น", await HtmlAsync<DeliveryReportView>(report));
        Assert.Equal(0m, report.Boxes);
    }

    [Fact] // D-6: a range with no delivery says so
    public async Task A_range_without_deliveries_prints_no_data()
    {
        var month = NewMonth();

        var report = await AsAsync(s => DeliveryReports.DeliveryAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        Assert.Equal(0, report.Rows);
        Assert.Contains("ไม่มีข้อมูล", await HtmlAsync<DeliveryReportView>(report));
        Assert.Contains("ไม่มีข้อมูล", await HtmlAsync<ManagerDeliveryView>(await AsAsync(s => DeliveryReports.ManagerAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)))));
        Assert.Contains("ไม่มีข้อมูล", await HtmlAsync<ShippingInspectionView>(await AsAsync(s => DeliveryReports.InspectionAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)))));
    }

    // ---------- the quality check before delivery ----------

    [Fact] // a strip for each customer delivered to; the boxes are Σกล่อง of RPT-07; the sample is at most 5
    public async Task The_inspection_has_a_strip_for_each_customer_with_boxes_and_sample()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var big = await OrderAsync(f, $"{f.TerritoryCode}-70-0001", f.Customer, month, month.AddDays(10), L(f.Product, 100, 10m));
        var small = await OrderAsync(f, $"{f.TerritoryCode}-70-0002", f.Contract, month, month.AddDays(10), L(f.Product, 10, 10m));
        await DeliverAsync(big, month.AddDays(3), "0100001", 60, 35);
        await DeliverAsync(big, month.AddDays(9), "0100002", 40, 5);
        await DeliverAsync(small, month.AddDays(4), "0100003", 10, 1);

        var report = await AsAsync(s => DeliveryReports.InspectionAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        Assert.Equal(2, report.Strips.Count);
        var bigStrip = report.Strips.Single(s => s.CustomerCode == f.CustomerCode);
        Assert.Equal((40, 5, month.AddDays(9)), (bigStrip.Boxes, bigStrip.Sample, bigStrip.DeliveryDate));
        Assert.Equal((1, 1), (report.Strips.Single(s => s.CustomerCode == f.ContractCode).Boxes, report.Strips.Single(s => s.CustomerCode == f.ContractCode).Sample));
        var html = await HtmlAsync<ShippingInspectionView>(report);
        Assert.Contains("Attribute Data", html);
        Assert.Contains(">40</span>กล่อง", html); // จำนวน 40 กล่อง
        Assert.Contains("ผู้จัดการฝ่ายสโตร์", html);
    }

    [Fact] // แก้ไข 15/12/2569 (สินค้าก่อนส่งให้ลูกค้า.pdf): a sheet of three strips a page, each with "LOCKTE CO.,LTD.", the title and the number on top and the
           // sign boxes at the bottom dated the last day of the range; วันที่ส่งใบสุ่ม and วันที่ตรวจสอบ printed with the delivery date
    public void The_inspection_is_laid_out_as_the_access_pdf()
    {
        var to = new DateOnly(2026, 12, 16);
        var strips = Enumerable.Range(1, 5).Select(i => new ShippingInspectionStrip($"03-05-00{i}", $"ลูกค้า {i}", to, 1, 1)).ToList();

        var html = System.Net.WebUtility.HtmlDecode(ReportBody.RenderAsync<ShippingInspectionView>(new()
        {
            ["Report"] = new ShippingInspectionReport(to.AddDays(-15), to, strips), ["DocumentNumber"] = "WI-QA033-1/2547 ฉบับที่ 3",
        }).GetAwaiter().GetResult());

        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(html, "<div class=\"qa\">").Count); // 3 + 2
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(html, "LOCKTE CO.,LTD.").Count);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(html, "<span class=\"no\">WI-QA033-1/2547 ฉบับที่ 3</span>").Count);
        Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(html, "วันที่ส่งใบสุ่ม<span class=\"fill\">16/12/2569</span>").Count);
        Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(html, "วันที่ตรวจสอบ<span class=\"fill\">16/12/2569</span>").Count);
        Assert.Equal(2 * 4, System.Text.RegularExpressions.Regex.Matches(html, "<td>16/12/2569</td>").Count); // the date row of the sign boxes, every page
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(html, "ผู้จัดการฝ่ายสโตร์").Count);
        Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(html, System.Text.RegularExpressions.Regex.Escape("(Specification)")).Count);
    }

    // ---------- RPT-08 ----------

    [Fact] // ทัน / ล่าช้า against the due date of the order; the percentage and the month in the head from the dates (D-5)
    public async Task The_manager_report_judges_each_order_against_its_due_date()
    {
        var f = await NewSetupAsync();
        var month = NewMonth();
        var inTime = await OrderAsync(f, $"{f.TerritoryCode}-70-0001", f.Customer, month, month.AddDays(10), L(f.Product, 10, 10m));
        var late = await OrderAsync(f, $"{f.TerritoryCode}-70-0002", f.Customer, month, month.AddDays(5), L(f.Product, 10, 20m));
        await DeliverAsync(inTime, month.AddDays(10), "0100001", 10, 1);
        await DeliverAsync(late, month.AddDays(8), "0100002", 10, 1);

        var report = await AsAsync(s => DeliveryReports.ManagerAsync(s.Get<SalesDeliveryReportDirectory>(), month, month.AddMonths(1).AddDays(-1)));

        Assert.Equal([(true, 100m), (false, 200m)], report.Rows.OrderBy(r => r.DeliveryDate).Select(r => (r.OnTime!.Value, r.Amount)).OrderByDescending(x => x.Item1));
        Assert.Equal((1, 1, 50m, 300m), (report.OnTime, report.Late, report.PercentOnTime, report.Amount));
        var html = await HtmlAsync<ManagerDeliveryView>(report);
        Assert.Contains("ล่าช้า", html); // spelt right
        Assert.DoesNotContain("ล้าช้า", html);
        Assert.Contains("ส่งทัน 50.00 %", html);
        Assert.Contains("Prepared by", html);
        Assert.Contains("Approved by", html);
        Assert.Equal($"รายงานการส่งสินค้าเดือน มีนาคม {month.Year + 543}", DeliveryReports.ManagerTitle(month, month.AddMonths(1).AddDays(-1)));
    }

    // ---------- เลขเอกสารควบคุม ----------

    [Fact] // the numbers as the samples print them, kept as master data (#52)
    public async Task The_control_numbers_are_the_ones_the_samples_print()
    {
        var printed = await AsAsync(async s =>
        {
            var numbers = s.Get<DocumentNumberService>();
            return new[] { DocumentKeys.DeliveryReport, DocumentKeys.ShippingInspection, DocumentKeys.ManagerDelivery, DocumentKeys.DeliverySchedule }
                .Select(key => numbers.PrintedTextAsync(key).Result).ToArray();
        });
        Assert.Equal(["WI-ST005-1/2551 ฉบับที่2", "WI-QA033-1/2547 ฉบับที่ 3", "WI-ST005-3/2551 ฉบับที่ 1", "PC-PD003-3/2547"], printed);
    }
}
