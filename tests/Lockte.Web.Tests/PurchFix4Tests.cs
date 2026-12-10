using Lockte.Purch;
using Lockte.Web.Components.Pages.Purch;
using Lockte.Web.Reports;
using Lockte.Web.Reports.Purch;

namespace Lockte.Web.Tests;

/// <summary>แก้ไขวัตถุดิบ ไฟล์ "แก้ไขครั้งที่ 4" (2026-12-10), without a database.</summary>
public sealed class PurchFix4Tests
{
    [Theory]
    [InlineData("690804-2", "690804")]
    [InlineData("690804-12", "690804")]
    [InlineData("690804", "690804")]
    [InlineData("D69-0074", "D69-0074")] // not a split order number
    public void An_order_number_is_shown_without_the_suffix_of_a_split(string stored, string shown)
        => Assert.Equal(shown, PurchaseOrderNo.Shown(stored));

    [Fact]
    public void Saving_an_untouched_number_keeps_the_stored_one()
    {
        Assert.Equal("690804-2", PurchaseOrderNo.ToStore("690804", "690804-2"));
        Assert.Equal("690999", PurchaseOrderNo.ToStore("690999", "690804-2"));
    }

    [Fact]
    public async Task The_list_not_yet_received_is_ruled_and_shows_the_number_without_the_suffix()
    {
        var line = new OutstandingReceiptLine("690804-2", new DateOnly(2026, 7, 2), 1, "แก๊ส", "ถัง", 150m, null, "ผู้ขายแก๊ส", null);
        var html = await ReportBody.RenderAsync<PurchOrderBacklogView>(new() { ["Lines"] = new List<OutstandingReceiptLine> { line } });
        Assert.Contains("<table class=\"grid\">", html);
        Assert.Contains("<td>690804</td>", html);
        Assert.DoesNotContain("690804-2", html);
    }

    [Fact]
    public void The_service_points_are_offered_from_5_down_to_1()
        => Assert.Equal([5, 4, 3, 2, 1], SupplierScore.Points5To1);

    [Fact]
    public void The_certificate_drop_down_reads_yes_no_or_blank()
    {
        Assert.True(ReceiptQa.Certificate("yes"));
        Assert.False(ReceiptQa.Certificate("no"));
        Assert.Null(ReceiptQa.Certificate(""));
    }
}
