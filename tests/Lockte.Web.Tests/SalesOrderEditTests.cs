using Lockte.SharedKernel;
using Lockte.Prod;
using Lockte.Sales;
using Lockte.SharedKernel.Persistence;
using Lockte.Web.Audit;

namespace Lockte.Web.Tests;

/// <summary>แก้ไข/ลบ ORDER (SCR-06, BR-012) through the public services of module ขายและส่งของ (#109): two sets of values per line, edited apart.</summary>
[Collection(LocalDbCollection.Name)]
public sealed class SalesOrderEditTests(LocalDbFixture db)
{

    private static string TerritoryCode() => TestCodes.Territory();

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private async Task<T> AsAsync<T>(Func<TestScope, Task<T>> action, string user = "sales1")
    {
        await using var scope = db.Scope(user);
        return await action(scope);
    }

    private async Task<int> SavedAsync(Task<Lockte.SharedKernel.ServiceResult> save)
    {
        var result = await save;
        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        return result.Id!.Value;
    }

    private static SalesOrderLineInput L(int product, decimal? quantity, decimal? price) => new(product, quantity, price);

    private sealed record Fixture(int Territory, int Customer, int Product1, int Product2, int Product3, string Number);

    private async Task<Fixture> NewFixtureAsync()
    {
        var code = TerritoryCode();
        var territory = await AsAsync(s => SavedAsync(s.Get<SalesTerritoryRegistry>().SaveAsync(new SalesTerritoryInput(null, code, "เขตแก้ไข ORDER", null, null))));
        var customer = await AsAsync(s => SavedAsync(s.Get<CustomerRegistry>().SaveAsync(new CustomerInput(null, Unique("96-01-"), "ร้านแก้ไข ORDER", null, SalesTerritoryId: territory))));
        int Product(string name) => AsAsync(s => SavedAsync(s.Get<ProductRegistry>().SaveAsync(new ProductInput(null, Unique("ZE"), name, null, Unit: "คู่")))).Result;
        return new Fixture(territory, customer, Product("สินค้า ก"), Product("สินค้า ข"), Product("สินค้า ค"), $"{code}-69-0189");
    }

    private async Task<SalesOrderDto> NewOrderAsync(Fixture f, OrderEntryMode mode = OrderEntryMode.Print, string? number = null)
    {
        var saved = await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(number ?? f.Number, new DateOnly(2026, 10, 26), f.Customer, null, f.Territory,
            new DateOnly(2026, 11, 2), "60 วัน", "หมายเหตุ", [L(f.Product1, 50, 10m), L(f.Product2, 100, 10m), L(f.Product3, 30, 2m)]), mode));
        Assert.True(saved.Succeeded, string.Join(" ", saved.Errors));
        return (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(saved.Id!.Value)))!;
    }

    private Task<SalesOrderDto> ReloadAsync(int id) => AsAsync(async s => (await s.Get<SalesOrderDirectory>().GetAsync(id))!);

    private static SalesOrderHeadEdit Head(SalesOrderDto o) => new(o.OrderDate, o.CustomerId, o.CustomerName, o.SalesTerritoryId, o.DeliveryDate, o.PaymentTerms, o.Remark);

    private static SalesOrderLineEdit Edit(SalesOrderLineDto l, decimal? quantity, decimal? price) => new(l.Id, l.ProductId, quantity, price, RowVersion: l.RowVersion);

    // ---------- ประวัติใบ ORDER (UAT 2026-11-24) ----------

    [Fact]
    public async Task Order_history_shows_who_created_the_order_and_who_changed_what_from_what_to_what()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f); // by sales1
        var lookalike = await NewOrderAsync(f, number: f.Number + "9"); // "…01899" must not show under "…0189"
        await AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding, Head(order),
            [Edit(order.Lines[1], 80, 10m)]), user: "sales2");

        var entries = await AsAsync(s => s.Get<Lockte.Web.Audit.HistoryService>().ForOrderAsync($" {f.Number} "));

        var created = entries[0];
        Assert.Equal((Lockte.Web.Audit.HistoryService.OrderTable, HistoryActions.Added, "sales1", f.Number),
            (created.Table, created.Action, created.UserName, created.RowKey));
        Assert.Contains(created.Changes, c => c.Column == "เลขที่ ORDER" && c.NewValue == f.Number);
        Assert.Equal(3, entries.Count(e => e.Table == Lockte.Web.Audit.HistoryService.OrderLineTable && e.Action == HistoryActions.Added));
        var edit = entries.Single(e => e.Action == HistoryActions.Modified && e.Table == Lockte.Web.Audit.HistoryService.OrderLineTable);
        Assert.Equal(("sales2", $"{f.Number} #2"), (edit.UserName, edit.RowKey));
        Assert.Contains(edit.Changes, c => c.Column == "ยอดค้างส่ง" && decimal.Parse(c.OldValue!) == 100m && decimal.Parse(c.NewValue!) == 80m);
        Assert.DoesNotContain(entries, e => e.RowKey!.StartsWith(lookalike.OrderNo, StringComparison.Ordinal));
        Assert.Empty(await AsAsync(s => s.Get<Lockte.Web.Audit.HistoryService>().ForOrderAsync("  ")));
    }

    // ---------- ORDER เก่า: เลขที่ที่มีอยู่แล้วแสดงใบนั้น (แก้ไข 12/12/2569) ----------

    [Fact]
    public async Task A_number_already_used_finds_its_whole_order_and_a_new_or_partial_number_finds_none()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        var found = await AsAsync(s => s.Get<SalesOrderDirectory>().GetByNumberAsync($" {f.Number} "));
        Assert.Equal((order.Id, 3), (found!.Id, found.Lines.Count));
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().GetByNumberAsync(f.Number[..^1])));
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().GetByNumberAsync("  ")));
    }

    [Fact] // แก้ไข 12/12/2569: ระหว่างพิมพ์เลขที่ ขึ้นใบที่ตรง/ใกล้เคียง — ที่ขึ้นต้นด้วยที่พิมพ์มาก่อน
    public async Task Part_of_a_number_suggests_the_orders_that_contain_it_those_starting_with_it_first()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);
        var other = await NewOrderAsync(f, number: "X" + f.Number);

        var typed = f.Number[..^2]; // "SS-69-01"
        var found = await AsAsync(s => s.Get<SalesOrderDirectory>().SuggestByNumberAsync(typed, 200));
        var mine = found.Where(o => o.Id == order.Id || o.Id == other.Id).Select(o => o.OrderNo).ToList();
        Assert.Equal([f.Number, "X" + f.Number], mine);
        Assert.Equal((3, 1560m), (found.Single(o => o.Id == order.Id).Lines, found.Single(o => o.Id == order.Id).Amount));
        Assert.Empty(await AsAsync(s => s.Get<SalesOrderDirectory>().SuggestByNumberAsync(" ", 20)));
    }

    [Fact] // แก้ไข 12/12/2569: หน้าต่างเลือกลูกค้า/สินค้า — ใช้บ่อย = จำนวนใบในรอบปี, ล่าสุด = วันที่ใบล่าสุด
    public async Task A_customer_and_its_products_count_the_orders_they_are_on()
    {
        var f = await NewFixtureAsync();
        await NewOrderAsync(f);
        await NewOrderAsync(f, number: "X" + f.Number);

        var customers = await AsAsync(s => s.Get<SalesUsage>().CustomersAsync());
        var products = await AsAsync(s => s.Get<SalesUsage>().ProductsAsync());
        Assert.Equal(new Usage(2, new DateOnly(2026, 10, 26)), customers[f.Customer]);
        Assert.Equal(2, products[f.Product1].Count);
        Assert.Equal(new DateOnly(2026, 10, 26), products[f.Product1].Last);
    }

    [Fact] // the same for ผู้ขาย/วัตถุดิบ: the queries run (counted from whatever ใบสั่งซื้อ the database holds)
    public async Task Supplier_and_material_usage_can_be_counted()
    {
        var suppliers = await AsAsync(s => s.Get<Lockte.Purch.PurchUsage>().SuppliersAsync());
        var materials = await AsAsync(s => s.Get<Lockte.Purch.PurchUsage>().MaterialsAsync());
        Assert.All(suppliers.Values.Concat(materials.Values), u => Assert.True(u.Count >= 0 && u.Last is not null));
    }

    // ---------- เลื่อนบรรทัดขึ้นลง (แก้ไข 12/12/2569) ----------

    [Fact]
    public async Task Lines_take_their_numbers_in_the_order_the_page_lists_them_and_a_new_line_goes_where_it_was_put()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f); // #1 ก, #2 ข, #3 ค

        // the page moved ค to the top, then ก down, and put a new line between them
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding, Head(order),
            [Edit(order.Lines[2], 30, 2m), new SalesOrderLineEdit(null, f.Product1, 5, 1m), Edit(order.Lines[1], 100, 10m), Edit(order.Lines[0], 50, 10m)]))).Succeeded);

        var after = await ReloadAsync(order.Id);
        Assert.Equal([(1, f.Product3, 30m), (2, f.Product1, 5m), (3, f.Product2, 100m), (4, f.Product1, 50m)],
            after.Lines.OrderBy(l => l.LineNo).Select(l => (l.LineNo, l.ProductId, l.OutstandingQuantity)));
        Assert.Equal((50m, 30m), (after.Lines.Single(l => l.Id == order.Lines[0].Id).ReceivedQuantity, after.Lines.Single(l => l.Id == order.Lines[2].Id).ReceivedQuantity));
    }

    // ---------- แก้ (BR-012 #1) ----------

    [Fact]
    public async Task Editing_the_backorder_changes_its_quantity_and_amount_and_leaves_the_history_alone()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        var saved = await AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding, Head(order),
            [Edit(order.Lines[1], 80, 10m)]));

        Assert.True(saved.Succeeded);
        var after = await ReloadAsync(order.Id);
        Assert.Equal((80m, 800m), (after.Lines[1].OutstandingQuantity, after.Lines[1].OutstandingAmount)); // BR-012 #1: QTY 80, AMOUNT 800
        Assert.Equal((100m, 1000m), (after.Lines[1].ReceivedQuantity, after.Lines[1].ReceivedAmount)); // T-ORDER does not change
        Assert.Equal(order.Lines.Select(l => l.OutstandingQuantity).Where((_, i) => i != 1), after.Lines.Select(l => l.OutstandingQuantity).Where((_, i) => i != 1));
    }

    [Fact]
    public async Task Editing_the_history_changes_the_received_values_and_leaves_the_backorder_alone()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.History, Head(order),
            [Edit(order.Lines[0], 55, 12m)])));

        var after = await ReloadAsync(order.Id);
        Assert.Equal((55m, 660m), (after.Lines[0].ReceivedQuantity, after.Lines[0].ReceivedAmount));
        Assert.Equal((50m, 500m), (after.Lines[0].OutstandingQuantity, after.Lines[0].OutstandingAmount));
        Assert.Equal(12m, after.Lines[0].UnitPrice); // the price is the line's; the other side's amount is what it was
    }

    [Fact]
    public async Task The_head_is_shared_by_both_sides_and_the_number_does_not_change()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding,
            Head(order) with { DeliveryDate = new DateOnly(2026, 11, 15), PaymentTerms = "เงินสด", CustomerName = "ร้านแก้ชื่อ" }, [])));

        var after = await ReloadAsync(order.Id);
        Assert.Equal((new DateOnly(2026, 11, 15), "เงินสด", "ร้านแก้ชื่อ", f.Number), (after.DeliveryDate, after.PaymentTerms, after.CustomerName, after.OrderNo));
    }

    [Fact]
    public async Task A_line_can_be_added_to_one_side_and_edits_are_checked()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding, Head(order),
            [new SalesOrderLineEdit(null, f.Product1, 7, 3m), new SalesOrderLineEdit(null, f.Product2, null, 3m)]))).Succeeded);
        var after = await ReloadAsync(order.Id);
        Assert.Equal(4, after.Lines.Count);
        Assert.Equal((4, 7m, 21m, null, null), (after.Lines[3].LineNo, after.Lines[3].OutstandingQuantity, after.Lines[3].OutstandingAmount, after.Lines[3].ReceivedQuantity, after.Lines[3].ReceivedAmount));

        var blank = await AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, after.RowVersion, OrderSide.Outstanding, Head(after), [Edit(after.Lines[0], null, 10m)]));
        Assert.Equal(["บรรทัด 1: จำนวนว่าง — ใช้ปุ่มลบแถวเพื่อลบบรรทัด"], blank.Errors);
        var bad = await AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, after.RowVersion, OrderSide.Outstanding,
            Head(after) with { CustomerId = int.MaxValue }, [Edit(after.Lines[0], -1, 1m), new SalesOrderLineEdit(null, int.MaxValue, 1, 1m)]));
        Assert.Equivalent(new[] { "กรุณาเลือกลูกค้าที่มีในทะเบียนลูกค้า", "จำนวนและราคาต้องไม่ติดลบ", "กรุณาเลือกสินค้าที่มีในทะเบียนสินค้าทุกบรรทัด" }, bad.Errors);
    }

    [Fact]
    public async Task A_stale_edit_of_the_order_or_of_a_line_is_a_conflict()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding, Head(order) with { Remark = "คนแรกแก้" }, [Edit(order.Lines[0], 49, 10m)])));

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion,
            OrderSide.Outstanding, Head(order), [])));
        var fresh = await ReloadAsync(order.Id);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsAsync(s => s.Get<SalesOrderEditor>().SaveAsync(order.Id, fresh.RowVersion,
            OrderSide.Outstanding, Head(fresh), [Edit(order.Lines[0], 40, 10m)]))); // the line as loaded before the first edit
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, order.Lines[0].Id, OrderSide.Outstanding, order.Lines[0].RowVersion)));
    }

    // ---------- ลบบรรทัด ----------

    [Fact]
    public async Task Deleting_a_line_empties_one_side_and_the_line_goes_when_both_are_empty()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, order.Lines[2].Id, OrderSide.Outstanding, order.Lines[2].RowVersion))).Succeeded);
        var step1 = await ReloadAsync(order.Id);
        Assert.Equal((0m, null, 30m), (step1.Lines[2].OutstandingQuantity, step1.Lines[2].OutstandingAmount, step1.Lines[2].ReceivedQuantity)); // the history keeps it

        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, order.Lines[1].Id, OrderSide.History, step1.Lines[1].RowVersion))).Succeeded);
        var step2 = await ReloadAsync(order.Id);
        Assert.Equal((null, 100m), (step2.Lines[1].ReceivedQuantity, step2.Lines[1].OutstandingQuantity)); // the backorder keeps it

        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, order.Lines[1].Id, OrderSide.Outstanding, step2.Lines[1].RowVersion))).Succeeded);
        var step3 = await ReloadAsync(order.Id);
        Assert.Equal([1, 3], step3.Lines.Select(l => l.LineNo)); // empty on both sides: gone
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, order.Lines[1].Id, OrderSide.Outstanding, order.Lines[1].RowVersion))).Succeeded); // already gone
    }

    [Fact] // 24/12/2569: deleting the last line took the whole order with it without saying so
    public async Task The_screen_can_ask_whether_deleting_a_line_takes_the_whole_order()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f); // three lines, each with a ค้างส่ง and a รับ value
        Task<bool> Removes(int line, OrderSide side) => AsAsync(s => s.Get<SalesOrderEditor>().LineDeleteRemovesOrderAsync(order.Id, order.Lines[line].Id, side));

        Assert.False(await Removes(0, OrderSide.Outstanding)); // the other lines and the other side still hold values
        // empty the history side of every line: only the backorder is left, and its last line is the order
        foreach (var line in order.Lines)
        {
            var current = await ReloadAsync(order.Id);
            Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, line.Id, OrderSide.History, current.Lines.Single(l => l.Id == line.Id).RowVersion))).Succeeded);
        }
        Assert.False(await Removes(0, OrderSide.Outstanding)); // two backorder lines remain besides it
        foreach (var line in order.Lines.Take(2))
        {
            var current = await ReloadAsync(order.Id);
            Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, line.Id, OrderSide.Outstanding, current.Lines.Single(l => l.Id == line.Id).RowVersion))).Succeeded);
        }
        Assert.True(await Removes(2, OrderSide.Outstanding)); // the last line of the last side: the order goes with it
    }

    [Fact] // 24/12/2569: the list shows the orders that were deleted, read from the history
    public async Task A_deleted_order_is_listed_with_who_deleted_it_when_the_list_asks_for_them()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.History, order.RowVersion), "deleter1")).Succeeded);
        var current = await ReloadAsync(order.Id);
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.Outstanding, current.RowVersion), "deleter1")).Succeeded);
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().GetByNumberAsync(f.Number)));

        Task<PagedResult<SalesOrderListItem>> List(OrderListScope scope) => AsAsync(s => s.Get<SalesOrderDirectory>().SearchPageAsync(null, f.Number, 50, scope));
        Assert.Empty((await List(OrderListScope.Live)).Items);
        var only = (await List(OrderListScope.DeletedOnly)).Items.Single();
        Assert.Equal((f.Number, new DateOnly(2026, 10, 26), "ร้านแก้ไข ORDER", 3, "deleter1"), (only.OrderNo, only.OrderDate, only.CustomerName, only.Lines, only.DeletedBy));
        Assert.True(only.IsDeleted);
        Assert.Equal(50 * 10m + 100 * 10m + 30 * 2m, only.Amount);
        Assert.Contains((await List(OrderListScope.WithDeleted)).Items, o => o.OrderNo == f.Number && o.IsDeleted);
    }

    [Fact] // 24/12/2569: the headings of the list sort on the server, over every order, not only the ones shown
    public async Task The_list_sorts_by_the_heading_clicked_in_either_direction()
    {
        var f = await NewFixtureAsync();
        var first = await NewOrderAsync(f, number: f.Number);
        var second = await NewOrderAsync(f, number: f.Number[..^4] + "0190");
        Task<List<string>> Listed(OrderListSort sort, bool descending) => AsAsync(async s =>
            (await s.Get<SalesOrderDirectory>().SearchPageAsync(null, f.Number[..^4], 50, OrderListScope.Live, sort, descending)).Items.Select(o => o.OrderNo).ToList());

        Assert.Equal([first.OrderNo, second.OrderNo], await Listed(OrderListSort.OrderNo, false));
        Assert.Equal([second.OrderNo, first.OrderNo], await Listed(OrderListSort.OrderNo, true));
        Assert.Equal([second.OrderNo, first.OrderNo], await Listed(OrderListSort.OrderDate, true)); // same date: then the number
        Assert.Equal([first.OrderNo, second.OrderNo], await Listed(OrderListSort.Customer, false)); // same customer: then the number
    }

    // ---------- ลบทั้งใบ (BR-012 #3, AC-06 as #28/#29 changed it) ----------

    [Fact]
    public async Task Deleting_the_whole_backorder_closes_it_but_the_order_stays_in_the_history_and_its_number_stays_used()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.Outstanding, order.RowVersion))).Succeeded);

        var after = await ReloadAsync(order.Id);
        Assert.All(after.Lines, l => Assert.Equal((0m, null), (l.OutstandingQuantity, l.OutstandingAmount)));
        Assert.Equal(1560m, after.TotalReceivedAmount); // 50×10 + 100×10 + 30×2: still counted in the receipts
        Assert.True(after.InHistory);
        Assert.Empty(await AsAsync(s => s.Get<SalesOrderDirectory>().SearchAsync(new SalesOrderSearch(OrderSide.Outstanding, OrderNo: f.Number))));
        Assert.Single(await AsAsync(s => s.Get<SalesOrderDirectory>().SearchAsync(new SalesOrderSearch(OrderSide.History, OrderNo: f.Number))));

        var again = await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(f.Number, new DateOnly(2026, 10, 27), f.Customer, null, f.Territory, null, null, null,
            [L(f.Product1, 1, 1m)]), OrderEntryMode.Print));
        Assert.False(again.Succeeded); // the number is used
    }

    [Fact]
    public async Task An_order_left_with_no_line_on_either_side_is_deleted_and_its_number_can_be_used_again()
    {
        var f = await NewFixtureAsync();
        var onlyBackorder = await NewOrderAsync(f, OrderEntryMode.Save, number: f.Number + "-S");
        Assert.False(onlyBackorder.InHistory);

        // a backorder that was never in the history: deleting it deletes the order, and the number is free
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteOrderAsync(onlyBackorder.Id, OrderSide.Outstanding, onlyBackorder.RowVersion))).Succeeded);
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().FindByNumberAsync(onlyBackorder.OrderNo)));
        Assert.True((await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(onlyBackorder.OrderNo, new DateOnly(2026, 10, 27), f.Customer, null, f.Territory,
            null, null, null, [L(f.Product1, 1, 1m)]), OrderEntryMode.Print))).Succeeded);

        // an order in the history: close the backorder, then delete the history — nothing left, so the order and its number go
        var order = await NewOrderAsync(f);
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.Outstanding, order.RowVersion)));
        var closed = await ReloadAsync(order.Id);
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.History, closed.RowVersion))).Succeeded);
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().FindByNumberAsync(f.Number)));
        Assert.True((await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(f.Number, new DateOnly(2026, 10, 27), f.Customer, null, f.Territory,
            null, null, null, [L(f.Product1, 1, 1m)]), OrderEntryMode.Print))).Succeeded);
        Assert.True((await AsAsync(s => s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.History, closed.RowVersion))).Succeeded); // already gone
    }

    [Fact]
    public async Task Emptying_the_history_of_an_order_takes_it_out_of_the_receipts_but_keeps_the_backorder()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);

        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.History, order.RowVersion)));

        var after = await ReloadAsync(order.Id);
        Assert.False(after.InHistory);
        Assert.Equal(1560m, after.TotalOutstandingAmount);
        Assert.Empty(await AsAsync(s => s.Get<SalesOrderDirectory>().SearchAsync(new SalesOrderSearch(OrderSide.History, OrderNo: f.Number))));
    }

    // ---------- ค้น (SCR-06 3 แบบ) ----------

    [Fact]
    public async Task Orders_are_found_by_number_by_date_and_by_customer_on_each_side()
    {
        var f = await NewFixtureAsync();
        var a = await NewOrderAsync(f, number: f.Number + "A");
        var b = await NewOrderAsync(f, OrderEntryMode.Save, number: f.Number + "B");

        async Task<int[]> Ids(SalesOrderSearch search) => (await AsAsync(s => s.Get<SalesOrderDirectory>().SearchAsync(search))).Select(i => i.Id).ToArray();

        Assert.Equal([a.Id, b.Id], await Ids(new(OrderSide.Outstanding, OrderNo: f.Number)));
        Assert.Equal([b.Id], await Ids(new(OrderSide.Outstanding, OrderNo: f.Number + "B")));
        Assert.Equal([a.Id], await Ids(new(OrderSide.History, CustomerId: f.Customer))); // b was never printed
        Assert.Equal([a.Id, b.Id], await Ids(new(OrderSide.Outstanding, Date: new DateOnly(2026, 10, 26), CustomerId: f.Customer)));
        Assert.Empty(await Ids(new(OrderSide.Outstanding, Date: new DateOnly(1999, 1, 1), CustomerId: f.Customer)));
        var item = (await AsAsync(s => s.Get<SalesOrderDirectory>().SearchAsync(new(OrderSide.Outstanding, OrderNo: f.Number + "A")))).Single();
        Assert.Equal((3, 1560m, "ร้านแก้ไข ORDER"), (item.Lines, item.Amount, item.CustomerName));
    }

    [Fact]
    public async Task Edits_and_deletes_are_in_the_change_history()
    {
        var f = await NewFixtureAsync();
        var order = await NewOrderAsync(f);
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().SaveAsync(order.Id, order.RowVersion, OrderSide.Outstanding, Head(order), [Edit(order.Lines[1], 80, 10m)])), "sales7");
        var fresh = await ReloadAsync(order.Id);
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.History, fresh.RowVersion)), "sales7");
        var noHistory = await ReloadAsync(order.Id);
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.Outstanding, noHistory.RowVersion)), "sales7");

        await AsAsync(async s =>
        {
            var lines = await s.Get<HistoryService>().SearchAsync(new(Table: "บรรทัด ORDER", RowKey: f.Number + " #2"));
            Assert.Contains(lines, r => r is { Action: HistoryActions.Modified, Column: "ยอดค้างส่ง", UserName: "sales7" } && r.OldValue == "100.0000" && r.NewValue == "80");
            Assert.Contains(lines, r => r.Action == HistoryActions.Deleted);
            Assert.Contains(await s.Get<HistoryService>().SearchAsync(new(Table: "ORDER", RowKey: f.Number)), r => r.Action == HistoryActions.Deleted);
            return 0;
        });
    }

    [Fact] // แก้ไข 16/12/2569: ช่องค้นเลขที่ — บางส่วนก็ได้ (ขึ้นต้นด้วยมาก่อน) + แสดงทั้งหมด ใหม่สุดก่อน ทีละหน้า พร้อมจำนวนทั้งหมด
    public async Task The_number_finder_lists_part_matches_starting_ones_first_and_every_order_newest_first_a_page_at_a_time()
    {
        var f = await NewFixtureAsync();
        var core = f.Number[..^4]; // "<code>-69-"
        var first = await NewOrderAsync(f, number: core + "0101");
        var second = await NewOrderAsync(f, number: core + "0102");
        var inside = await NewOrderAsync(f, number: "9" + core + "0103");

        var found = await AsAsync(s => s.Get<SalesOrderDirectory>().SearchPageAsync(null, $" {core}01 ", 50));
        Assert.Equal(3, found.Total);
        Assert.Equal([second.Id, first.Id, inside.Id], found.Items.Select(o => o.Id)); // starting with it first, then the highest number
        Assert.Equal(3, found.Items[0].Lines);

        var paged = await AsAsync(s => s.Get<SalesOrderDirectory>().SearchPageAsync(null, core, 2));
        Assert.Equal((3, 2), (paged.Total, paged.Items.Count));

        var all = await AsAsync(s => s.Get<SalesOrderDirectory>().SearchPageAsync(OrderSide.Outstanding, null, 50));
        Assert.True(all.Total >= 3 && all.Items.Count == Math.Min(50, all.Total));
        Assert.Equal(all.Items.OrderByDescending(o => o.OrderDate).Select(o => o.OrderDate), all.Items.Select(o => o.OrderDate)); // newest first
        Assert.Equal(3, (await AsAsync(s => s.Get<SalesOrderDirectory>().SearchPageAsync(OrderSide.History, core, 50))).Total); // a printed ORDER keeps the sales side too
    }

}

/// <summary>The data of the printed ใบ SALE ORDER (RPT-01, #110): the ค้างส่ง values only, in line order (⚠ RPT-01: printed from T-ODD).</summary>
[Collection(LocalDbCollection.Name)]
public sealed class SaleOrderPrintDataTests(LocalDbFixture db)
{
    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private async Task<T> AsAsync<T>(Func<TestScope, Task<T>> action)
    {
        await using var scope = db.Scope("sales1");
        return await action(scope);
    }

    private async Task<int> SavedAsync(Task<Lockte.SharedKernel.ServiceResult> save)
    {
        var result = await save;
        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        return result.Id!.Value;
    }

    [Fact]
    public async Task The_print_has_the_backorder_lines_with_their_values_and_nothing_for_an_order_delivered_in_full()
    {
        var code = "P" + Guid.NewGuid().ToString("N")[..3].ToUpperInvariant();
        var territory = await AsAsync(s => SavedAsync(s.Get<SalesTerritoryRegistry>().SaveAsync(new SalesTerritoryInput(null, code, "เขตพิมพ์", null, null))));
        var customer = await AsAsync(s => SavedAsync(s.Get<CustomerRegistry>().SaveAsync(new CustomerInput(null, Unique("95-"), "ร้านพิมพ์ ORDER", null, SalesTerritoryId: territory))));
        var p1 = await AsAsync(s => SavedAsync(s.Get<ProductRegistry>().SaveAsync(new ProductInput(null, Unique("ZP"), "สินค้า พิมพ์ ก", null, Unit: "คู่"))));
        var p2 = await AsAsync(s => SavedAsync(s.Get<ProductRegistry>().SaveAsync(new ProductInput(null, Unique("ZP"), "สินค้า พิมพ์ ข", null, Unit: "ชิ้น"))));
        var number = $"{code}-69-0001";
        var saved = await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(number, new DateOnly(2026, 10, 17), customer, null, territory, null, "30", "หมายเหตุพิมพ์",
            [new SalesOrderLineInput(p1, 50, 65m), new SalesOrderLineInput(p2, 10, 2.5m)]), OrderEntryMode.Print));
        var order = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(saved.Id!.Value)))!;

        var print = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetPrintAsync(order.Id)))!;
        Assert.Equal((number, "30", code, "หมายเหตุพิมพ์", 3275m), (print.OrderNo, print.PaymentTerms, print.SalesTerritoryCode, print.Remark, print.Total));
        Assert.Equal([(1, "คู่", 50m, 3250m), (2, "ชิ้น", 10m, 25m)], print.Lines.Select(l => (l.LineNo, l.Unit, l.Quantity, l.Amount)));

        // one line delivered in full (its ค้างส่ง closed): it is not on the sheet, the history still has it
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().DeleteLineAsync(order.Id, order.Lines[0].Id, OrderSide.Outstanding, order.Lines[0].RowVersion)));
        var after = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetPrintAsync(order.Id)))!;
        Assert.Equal([2], after.Lines.Select(l => l.LineNo));
        Assert.Equal(25m, after.Total);

        var closed = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(order.Id)))!;
        await AsAsync(s => SavedAsync(s.Get<SalesOrderEditor>().DeleteOrderAsync(order.Id, OrderSide.Outstanding, closed.RowVersion)));
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().GetPrintAsync(order.Id)));
        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().GetPrintAsync(int.MaxValue)));
    }

}
