using Lockte.Sales;
using Lockte.Web.Components;
using Lockte.Web.Reports;

namespace Lockte.Web.Tests;

/// <summary>UAT-33 (#414), แก้ไข 12/12/2569: the รหัสลูกค้า pick-box — the code or name contains the text (prefixes first), the list is complete and sorted.</summary>
[Collection(LocalDbCollection.Name)]
public sealed class CustomerSearchTests(LocalDbFixture db)
{
    private static string Letters(int n) => new(Enumerable.Range(0, n).Select(_ => (char)('a' + Random.Shared.Next(26))).ToArray());

    private async Task AddAsync(string code, string name, string? address = null)
    {
        await using var scope = db.Scope("sales1");
        var result = await scope.Get<CustomerRegistry>().SaveAsync(new CustomerInput(null, code, name, null, CreditDays: 30, Address: address, Province: "จังหวัดทดสอบ"));
        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
    }

    private async Task<IReadOnlyList<CustomerDto>> SearchAsync(string? text)
    {
        await using var scope = db.Scope("sales1");
        return await scope.Get<CustomerDirectory>().SearchAsync(text);
    }

    [Fact] // แก้ไข 12/12/2569: the digits anywhere in the code (*05*), codes that start with them first, then the rest — each by รหัส
    public async Task A_code_search_finds_the_digits_anywhere_with_prefixes_first()
    {
        var p = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        await AddAsync($"02-{p}-005", "ร้านทดสอบ " + Letters(8));
        await AddAsync($"{p}-02-001", "ร้านทดสอบ " + Letters(8));
        await AddAsync($"01-{p}-005", "ร้านทดสอบ " + Letters(8));
        await AddAsync($"{p}-01-001", "ร้านทดสอบ " + Letters(8));

        var found = (await SearchAsync(p)).Select(c => c.Code).ToList();

        Assert.Equal([$"{p}-01-001", $"{p}-02-001", $"01-{p}-005", $"02-{p}-005"], found);
    }

    [Fact] // the name contains the text too, any case — a code that contains it and a name that contains it both come back
    public async Task A_search_finds_the_name_or_the_code_in_any_case()
    {
        var tag = Letters(10);
        var p = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        await AddAsync($"{p}-01-001", $"ร้าน {tag.ToUpperInvariant()} ยนต์");
        await AddAsync($"{p}-01-002", "ร้านทดสอบ " + Letters(8));

        var byName = (await SearchAsync(tag)).Select(c => c.Code).ToList();

        Assert.Equal([$"{p}-01-001"], byName);
    }

    [Fact] // letters search the name (anywhere in it), not the code
    public async Task A_text_search_finds_the_name()
    {
        var tag = Letters(12);
        await AddAsync("77-" + Random.Shared.Next(10_000_000, 99_999_999), $"บริษัท {tag} จำกัด");

        var found = await SearchAsync(tag);

        Assert.Single(found);
        Assert.Contains(tag, found[0].Name);
    }

    [Fact] // the old cap was 50 rows: 60 customers of one prefix all come back, by รหัส
    public async Task More_than_the_old_cap_of_50_are_all_listed_in_code_order()
    {
        var p = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        for (var i = 60; i >= 1; i--) await AddAsync($"{p}-{i:000}", "ร้านทดสอบ " + Letters(6));

        var found = (await SearchAsync(p)).Select(c => c.Code).ToList();

        Assert.Equal(60, found.Count);
        Assert.Equal(found.OrderBy(c => c, StringComparer.Ordinal).ToList(), found);
    }

    // ---------- แก้ไข Au/1: "กรุณาเลือกลูกค้า" while the box shows a customer ----------

    private async Task<CustomerDto?> ResolveAsync(string? text)
    {
        await using var scope = db.Scope("sales1");
        return await scope.Get<CustomerDirectory>().ResolveTextAsync(text);
    }

    [Fact] // the box lost its value (the text was emptied, then came back) but still shows "รหัส  ชื่อ": the text names the customer
    public async Task The_text_a_pick_box_shows_turns_back_into_its_customer()
    {
        var p = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        var name = "ร้านทดสอบ " + Letters(8);
        await AddAsync($"{p}-07-015", name);
        await AddAsync($"{p}-07-0150", "ร้านทดสอบ " + Letters(8)); // a longer code with the same start is not it

        var shown = await ResolveAsync($"{p}-07-015  {name}"); // the box's own text (ToStringFunc)
        var typed = await ResolveAsync($" {p}-07-015 ");        // the code typed again and left without picking

        Assert.Equal($"{p}-07-015", shown?.Code);
        Assert.Equal($"{p}-07-015", typed?.Code);
    }

    [Theory] // a code that does not exist, a prefix only, or a name: nothing is chosen for the user
    [InlineData("99999999-99-999  ร้านไม่มี")]
    [InlineData("04")]
    [InlineData("ร้านทดสอบ")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_text_that_names_no_customer_by_code_resolves_to_nothing(string? text)
        => Assert.Null(await ResolveAsync(text));
}
