using Lockte.Sales;
using Lockte.Web.Components;
using Lockte.Web.Reports;

namespace Lockte.Web.Tests;

/// <summary>UAT-33 (#414), no database: the search rule over a list and the seven columns of a pick-box row.</summary>
public sealed class CustomerPickerTests
{
    [Theory]
    [InlineData("05", true)]
    [InlineData("05-0", true)]
    [InlineData("-", true)]
    [InlineData("ร้าน", false)]
    [InlineData("A05", false)]
    [InlineData("05 ", false)] // callers trim first
    public void Digits_and_dashes_only_are_a_code(string term, bool isCode) => Assert.Equal(isCode, CustomerSearch.IsCodeTerm(term));

    private static CustomerDto Customer(string code, string name) => new(1, code, name, [], 30, "9 หมู่ 1 ต.ทดสอบ", Province: "จังหวัดทดสอบ", SalesTerritoryCode: "05", Remark: "ส่งช่วงเช้า");

    [Fact] // the in-memory rule (a pick-box with its own candidates) is the same as the register's
    public void Filtering_a_list_in_memory_follows_the_same_rule()
    {
        var list = new[] { Customer("05-02-001", "ข"), Customer("01-01-005", "ร้านห้า"), Customer("05-01-001", "ก") };

        Assert.Equal(["05-01-001", "05-02-001", "01-01-005"], CustomerSearch.Filter(list, "05").Select(c => c.Code)); // *05*, prefixes first
        Assert.Equal(["01-01-005"], CustomerSearch.Filter(list, "ร้านห้า").Select(c => c.Code));
        Assert.Equal(["01-01-005"], CustomerSearch.Filter(list, "1-01-0").Select(c => c.Code));
        Assert.Equal(3, CustomerSearch.Filter(list, "").Count());
    }

    [Fact] // any case: abc finds ABC in the name
    public void Filtering_ignores_case()
        => Assert.Equal(["01-01-001"], CustomerSearch.Filter([Customer("01-01-001", "SKR Service"), Customer("01-01-002", "ร้าน")], "skr").Select(c => c.Code));

    [Theory] // แก้ไข 12/12/2569: the typed text is split out of a cell, every occurrence, any case
    [InlineData("01-01-005", "05", "01-01-0|[05]")]
    [InlineData("05-05-001", "05", "[05]|-|[05]|-001")]
    [InlineData("S.K.R.Service", "k.r", "S.|[K.R]|.Service")]
    [InlineData("ร้านทดสอบ", "", "ร้านทดสอบ")]
    [InlineData("ร้านทดสอบ", "  ", "ร้านทดสอบ")]
    [InlineData("ร้านทดสอบ", "xyz", "ร้านทดสอบ")]
    [InlineData("ร้านทดสอบ", " ทดสอบ ", "ร้าน|[ทดสอบ]")]
    public void Highlight_splits_the_text_at_every_occurrence(string text, string term, string expected)
        => Assert.Equal(expected, string.Join("|", HighlightText.Split(text, term).Select(p => p.Hit ? $"[{p.Part}]" : p.Part)));

    [Fact] // the found text is bold red in every cell that has it; a cell's own markup characters stay text
    public async Task A_row_highlights_the_typed_text_in_every_cell_safely()
    {
        var customer = Customer("01-01-005", "<i>05</i> ร้าน") with { Remark = "โทร 05" };
        var html = await ReportBody.RenderAsync<CustomerPickerRow>(new() { [nameof(CustomerPickerRow.Customer)] = customer, [nameof(CustomerPickerRow.Term)] = "05" });

        Assert.Contains("<b style=\"color:red\">05</b>", html);
        Assert.Equal(4, System.Text.RegularExpressions.Regex.Matches(html, "<b style=\"color:red\">05</b>").Count); // code, name, sale, remark
        Assert.DoesNotContain("<i>", html);
        Assert.Contains("&lt;i&gt;", html);
    }

    [Fact] // the seven columns of the legacy combo, in order, each a single line
    public async Task A_row_shows_the_seven_columns_in_order()
    {
        var html = System.Net.WebUtility.HtmlDecode(await ReportBody.RenderAsync<CustomerPickerRow>(new() { [nameof(CustomerPickerRow.Customer)] = Customer("05-01-001", "ร้านทดสอบ") }));

        var cells = System.Text.RegularExpressions.Regex.Matches(html, "<span class=\"(cp-[a-z]+)\"[^>]*>([^<]*)</span>").Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToList();

        Assert.Equal(
            [("cp-code", "05-01-001"), ("cp-name", "ร้านทดสอบ"), ("cp-addr", "9 หมู่ 1 ต.ทดสอบ"), ("cp-sale", "05"), ("cp-credit", "30 วัน"), ("cp-prov", "จังหวัดทดสอบ"), ("cp-remark", "ส่งช่วงเช้า")],
            cells);
        Assert.Contains("white-space:nowrap", html);
    }

    [Theory] // แก้ไข Au/1: the รหัส at the start of the box's text, or nothing
    [InlineData("04-07-015  KT ทดสอบ", "04-07-015")]
    [InlineData("  04-07-015", "04-07-015")]
    [InlineData("04-07-015", "04-07-015")]
    [InlineData("ร้าน 04-07-015", null)]
    [InlineData("--", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void The_code_of_a_pick_box_text_is_its_first_word_when_that_is_a_code(string? text, string? code)
        => Assert.Equal(code, CustomerSearch.CodeOf(text));

    [Fact] // the same over a list in memory (Candidates): exact รหัส only
    public void Resolving_over_a_list_takes_the_exact_code()
    {
        var list = new[] { Customer("05-01-0010", "ข"), Customer("05-01-001", "ก") };

        Assert.Equal("ก", CustomerSearch.Resolve(list, "05-01-001  ก")?.Name);
        Assert.Null(CustomerSearch.Resolve(list, "05-01"));
    }
}
