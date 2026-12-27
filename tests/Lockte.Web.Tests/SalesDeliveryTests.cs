using Lockte.SharedKernel;
using Lockte.Prod;
using Lockte.Sales;
using Lockte.SharedKernel.Persistence;
using Lockte.Web.Audit;

namespace Lockte.Web.Tests;

/// <summary>บันทึกการส่งของ (SCR-08, BR-003, BR-004) and แก้ไข/ลบรายการส่ง (SCR-09, BR-014) through the public services of module ขายและส่งของ (#111).</summary>
[Collection(LocalDbCollection.Name)]
public sealed class SalesDeliveryTests(LocalDbFixture db)
{

    private static string TerritoryCode() => TestCodes.Territory();

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    private async Task<T> AsAsync<T>(Func<TestScope, Task<T>> action, string user = "store1")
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

    private sealed record Setup(int Territory, int Customer, int Product, string Number);

    private async Task<Setup> NewSetupAsync()
    {
        var code = TerritoryCode();
        var territory = await AsAsync(s => SavedAsync(s.Get<SalesTerritoryRegistry>().SaveAsync(new SalesTerritoryInput(null, code, "เขตส่งของ", null, null))));
        var customer = await AsAsync(s => SavedAsync(s.Get<CustomerRegistry>().SaveAsync(new CustomerInput(null, Unique("94-01-"), "ร้านส่งของ", null, SalesTerritoryId: territory))));
        var product = await AsAsync(s => SavedAsync(s.Get<ProductRegistry>().SaveAsync(new ProductInput(null, Unique("ZD"), "สินค้าส่งของ", null, Unit: "คู่"))));
        return new Setup(territory, customer, product, $"{code}-69-0001");
    }

    private async Task<SalesOrderDto> NewOrderAsync(Setup f, decimal quantity, decimal price, string? number = null, OrderEntryMode mode = OrderEntryMode.Print)
    {
        var saved = await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(number ?? f.Number, new DateOnly(2026, 10, 17), f.Customer, null, f.Territory,
            new DateOnly(2026, 10, 24), "30", null, [new SalesOrderLineInput(f.Product, quantity, price)]), mode));
        Assert.True(saved.Succeeded, string.Join(" ", saved.Errors));
        return (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(saved.Id!.Value)))!;
    }

    private Task<IReadOnlyList<DeliveryLineDto>> LinesAsync(string number) => AsAsync(s => s.Get<SalesDeliveryDirectory>().GetLinesAsync(number));

    private async Task TypeAsync(DeliveryLineDto line, decimal? quantity, string? invoice = "0103646", string? lot = null, DateOnly? date = null, int? invoiceLine = 1, decimal? boxes = null)
        => await AsAsync(s => SavedAsync(s.Get<SalesDeliveryRegistry>().SetPendingAsync(line.LineId, line.RowVersion,
            new PendingDeliveryInput(date ?? new DateOnly(2026, 10, 20), invoice, invoiceLine, quantity, lot, boxes))));

    // ---------- BR-003 ----------

    [Fact] // BR-003 #1, AC-04: sent in full → a "ครบ" delivery, the backorder line closed
    public async Task A_line_sent_in_full_is_recorded_as_complete_and_leaves_the_backorder()
    {
        var f = await NewSetupAsync();
        var order = await NewOrderAsync(f, 100, 10m);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 100, lot: "ab1", boxes: 5);

        var result = await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Assert.Equal((1, 0, 0), (result.Complete, result.Partial, result.Zero));
        var delivery = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Single();
        Assert.Equal((100m, 1000m, true, "AB1", 5m, "0103646", 1, new DateOnly(2026, 10, 20)),
            (delivery.Quantity, delivery.Amount, delivery.Complete, delivery.Lot, delivery.Boxes, delivery.InvoiceNo, delivery.InvoiceLine, delivery.DeliveryDate));
        Assert.Equal((f.Number, 1, 10m, new DateOnly(2026, 10, 17), new DateOnly(2026, 10, 24), "สินค้าส่งของ"),
            (delivery.OrderNo, delivery.LineNo, delivery.UnitPrice, delivery.OrderDate, delivery.DueDate, delivery.ProductName)); // the copy of the line
        Assert.Empty(await LinesAsync(f.Number)); // gone from the backorder
        var after = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(order.Id)))!;
        Assert.Equal((0m, null, 1000m), (after.Lines[0].OutstandingQuantity, after.Lines[0].OutstandingAmount, after.Lines[0].ReceivedAmount)); // the history of the order keeps its รับ
        Assert.Empty(await AsAsync(s => s.Get<SalesOrderDirectory>().SearchAsync(new SalesOrderSearch(OrderSide.Outstanding, OrderNo: f.Number))));
    }

    [Fact] // BR-003 #2, AC-05: 100, sent 40 at 10 → delivery 400, backorder 60 worth 600, the typed fields cleared
    public async Task A_part_delivery_leaves_the_rest_on_the_backorder()
    {
        var f = await NewSetupAsync();
        var order = await NewOrderAsync(f, 100, 10m);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 40);

        var result = await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Assert.Equal((0, 1, 0), (result.Complete, result.Partial, result.Zero));
        var delivery = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Single();
        Assert.Equal((40m, 400m, false), (delivery.Quantity, delivery.Amount, delivery.Complete));
        var line = (await LinesAsync(f.Number)).Single();
        Assert.Equal((60m, null, null, null, null), (line.OutstandingQuantity, line.Quantity, line.InvoiceNo, line.DeliveryDate, line.Lot)); // the fields are cleared, the line goes on
        var after = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(order.Id)))!;
        Assert.Equal((60m, 600m, 100m, 1000m), (after.Lines[0].OutstandingQuantity, after.Lines[0].OutstandingAmount, after.Lines[0].ReceivedQuantity, after.Lines[0].ReceivedAmount));
    }

    [Fact] // BR-003 #3 ⚠: nothing stops a delivery of more than the backorder
    public async Task Sending_more_than_the_backorder_is_not_stopped_and_makes_it_negative()
    {
        var f = await NewSetupAsync();
        var order = await NewOrderAsync(f, 100, 10m);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 120);

        var result = await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Assert.Equal((0, 1, 0), (result.Complete, result.Partial, result.Zero)); // "ไม่ครบ" (b)
        var line = (await LinesAsync(f.Number)).Single();
        Assert.Equal(-20m, line.OutstandingQuantity); // still on the backorder, as in Access
        var after = (await AsAsync(s => s.Get<SalesOrderDirectory>().GetAsync(order.Id)))!;
        Assert.Equal(-200m, after.Lines[0].OutstandingAmount);
    }

    [Fact] // BR-003 #4: a quantity of 0 is recorded and removed at once
    public async Task A_quantity_of_zero_records_nothing_and_changes_nothing()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 0);

        var result = await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Assert.Equal((0, 0, 1), (result.Complete, result.Partial, result.Zero));
        Assert.Empty(await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number))));
        var line = (await LinesAsync(f.Number)).Single();
        Assert.Equal((100m, null), (line.OutstandingQuantity, line.Quantity));
    }

    [Fact] // BR-003: the typed fields are kept as soon as they are typed — and "บันทึก" processes every order, not the chosen one
    public async Task Typed_deliveries_are_kept_and_the_button_processes_every_order()
    {
        var f = await NewSetupAsync();
        var second = f with { Number = f.Number.Replace("-0001", "-0002") };
        await NewOrderAsync(f, 100, 10m);
        await NewOrderAsync(second, 30, 2m, second.Number);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 25, lot: "x9");
        await TypeAsync((await LinesAsync(second.Number)).Single(), 30);

        // a new session sees what was typed
        var typed = (await LinesAsync(f.Number)).Single();
        Assert.Equal((25m, 250m, "X9", "0103646"), (typed.Quantity, typed.Amount, typed.Lot, typed.InvoiceNo));
        Assert.True(await AsAsync(s => s.Get<SalesDeliveryDirectory>().CountPendingAsync()) >= 2);

        var result = await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Assert.True(result.Total >= 2);
        Assert.Equal(25m, (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Single().Quantity);
        Assert.Equal(30m, (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: second.Number)))).Single().Quantity);
        Assert.Equal(0, await AsAsync(s => s.Get<SalesDeliveryDirectory>().CountPendingAsync()));
    }

    [Fact] // BR-004: DL_NET follows DL_QTY (and the price) as the quantity is typed
    public async Task The_value_of_a_delivery_follows_the_quantity_typed()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 45.5m);
        var line = (await LinesAsync(f.Number)).Single();
        await TypeAsync(line, 40);
        var again = (await LinesAsync(f.Number)).Single();
        Assert.Equal(1820m, again.Amount);
        await AsAsync(s => SavedAsync(s.Get<SalesDeliveryRegistry>().SetPendingAsync(again.LineId, again.RowVersion, new PendingDeliveryInput(null, null, null, null, null, null))));
        Assert.Null((await LinesAsync(f.Number)).Single().Amount);
    }

    [Fact]
    public async Task Lines_are_listed_by_invoice_number_and_the_input_is_checked()
    {
        var f = await NewSetupAsync();
        var saved = await AsAsync(s => s.Get<SalesOrderRegistry>().CreateAsync(new SalesOrderInput(f.Number, new DateOnly(2026, 10, 17), f.Customer, null, f.Territory, null, null, null,
            [new SalesOrderLineInput(f.Product, 5, 1m), new SalesOrderLineInput(f.Product, 6, 1m), new SalesOrderLineInput(f.Product, 7, 1m)]), OrderEntryMode.Print));
        Assert.True(saved.Succeeded);
        var lines = await LinesAsync(f.Number);
        await TypeAsync(lines[0], 1, invoice: "0000009");
        await TypeAsync(lines[1], 1, invoice: "0000002");

        var listed = await LinesAsync(f.Number);
        // lines with no invoice first, then by invoice number
        Assert.Equal([3, 2, 1], listed.Select(l => l.LineNo));

        var bad = await AsAsync(s => s.Get<SalesDeliveryRegistry>().SetPendingAsync(listed[0].LineId, listed[0].RowVersion, new PendingDeliveryInput(null, "123456789012", null, -1, null, null)));
        Assert.Equivalent(new[] { "เลขที่บิลยาวได้ไม่เกิน 11 ตัว", "จำนวนส่งและจำนวนกล่องต้องไม่ติดลบ" }, bad.Errors);
        var line = listed[0];
        await TypeAsync(line, 2); // a typed row changes its rowversion: the old copy is stale
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsAsync(s => s.Get<SalesDeliveryRegistry>().SetPendingAsync(line.LineId, line.RowVersion,
            new PendingDeliveryInput(null, null, null, 3, null, null))));
    }

    [Fact] // BR-003 step 6 + BR-012: an order that was never printed and is delivered in full disappears, its deliveries stay
    public async Task A_backorder_not_in_the_history_that_is_delivered_in_full_goes_but_its_deliveries_stay()
    {
        var f = await NewSetupAsync();
        var order = await NewOrderAsync(f, 10, 3m, mode: OrderEntryMode.Save);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 10);

        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Assert.Null(await AsAsync(s => s.Get<SalesOrderDirectory>().FindByNumberAsync(f.Number)));
        Assert.Equal(30m, (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Single().Amount);
        var customer = (await AsAsync(s => s.Get<CustomerDirectory>().GetAsync(f.Customer)))!;
        var refused = await AsAsync(s => s.Get<CustomerRegistry>().DeleteAsync(f.Customer, customer.RowVersion)); // the history of deliveries refers to it
        Assert.False(refused.Succeeded);
        Assert.NotNull(order);
    }

    // ---------- BR-014 ----------

    [Fact] // BR-014 #1, #2: the value follows the quantity; deleting does not give the backorder back
    public async Task A_delivery_can_be_edited_and_deleted_without_touching_the_backorder()
    {
        var f = await NewSetupAsync();
        var order = await NewOrderAsync(f, 100, 10m);
        await TypeAsync((await LinesAsync(f.Number)).Single(), 40);
        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());
        var delivery = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(InvoiceNo: "0103646", OrderNo: f.Number)))).Single();

        DeliveryEdit Edit(DeliveryDto d, decimal quantity, string? lot = null) => new(d.OrderNo, d.OrderDate, d.CustomerId, d.CustomerName, d.SalesTerritoryId, d.ProductId,
            d.ProductName, d.Unit, d.UnitPrice, d.DueDate, d.DeliveryDate, d.InvoiceNo, d.InvoiceLine, lot ?? d.Lot, quantity, d.Boxes, d.RowVersion);

        Assert.True((await AsAsync(s => s.Get<SalesDeliveryEditor>().SaveAsync(delivery.Id, Edit(delivery, 50, "lot-z")))).Succeeded);
        var edited = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().GetAsync(delivery.Id)))!;
        Assert.Equal((50m, 500m, "LOT-Z"), (edited.Quantity, edited.Amount, edited.Lot)); // BR-014 #1: DL_NET 500
        var backorder = (await LinesAsync(f.Number)).Single();
        Assert.Equal(60m, backorder.OutstandingQuantity); // the order does not follow (⚠ Q-57)

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsAsync(s => s.Get<SalesDeliveryEditor>().SaveAsync(delivery.Id, Edit(delivery, 55))));
        var bad = await AsAsync(s => s.Get<SalesDeliveryEditor>().SaveAsync(delivery.Id, Edit(edited, -1) with { CustomerId = int.MaxValue, ProductId = int.MaxValue }));
        Assert.Equivalent(new[] { "จำนวน ราคา และจำนวนกล่องต้องไม่ติดลบ", "กรุณาเลือกลูกค้าที่มีในทะเบียนลูกค้า", "กรุณาเลือกสินค้าที่มีในทะเบียนสินค้า" }, bad.Errors);

        Assert.True((await AsAsync(s => s.Get<SalesDeliveryEditor>().DeleteAsync(delivery.Id, edited.RowVersion))).Succeeded);
        Assert.Empty(await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number))));
        Assert.Equal(60m, (await LinesAsync(f.Number)).Single().OutstandingQuantity); // BR-014 #2: the backorder is not given back
        Assert.True((await AsAsync(s => s.Get<SalesDeliveryEditor>().DeleteAsync(delivery.Id, edited.RowVersion))).Succeeded); // already gone
        Assert.NotNull(order);
    }

    [Fact]
    public async Task Deliveries_are_found_by_invoice_by_order_and_by_day_and_are_in_the_change_history()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var invoice = Unique("I")[..7];
        var line = (await LinesAsync(f.Number)).Single();
        await TypeAsync(line, 40, invoice: invoice, date: new DateOnly(2026, 11, 2));
        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        Task<IReadOnlyList<DeliveryDto>> Find(DeliverySearch search) => AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(search));
        Assert.Single(await Find(new(InvoiceNo: invoice)));
        Assert.Single(await Find(new(OrderNo: f.Number, Date: new DateOnly(2026, 11, 2))));
        Assert.Empty(await Find(new(InvoiceNo: invoice, Date: new DateOnly(2026, 11, 3))));

        await AsAsync(async s =>
        {
            var rows = await s.Get<HistoryService>().SearchAsync(new(Table: "การส่งของ", RowKey: $"{f.Number} #1 {invoice}"));
            Assert.Contains(rows, r => r is { Action: HistoryActions.Added, Column: "จำนวนส่ง", UserName: "store1" });
            return 0;
        });
    }

    [Fact] // แก้ไข 14/12/2569: ระหว่างพิมพ์เลขที่บิล ขึ้นบิลที่ตรง/ใกล้เคียง — ที่ขึ้นต้นด้วยที่พิมพ์มาก่อน, 0 นำหน้าไม่หาย
    public async Task Part_of_an_invoice_number_suggests_the_bills_that_contain_it_those_starting_with_it_first()
    {
        var f = await NewSetupAsync();
        var second = f with { Number = f.Number[..^1] + "2" };
        await NewOrderAsync(f, 100, 10m);
        await NewOrderAsync(second, 50, 2m);
        var core = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
        var starts = "0" + core;  // "0AB12C" — the bill that starts with what is typed
        var inside = "9" + starts; // "90AB12C" — contains it further in
        var lines = await LinesAsync(f.Number);
        await TypeAsync(lines.Single(), 40, invoice: inside, date: new DateOnly(2026, 11, 2));
        await TypeAsync((await LinesAsync(second.Number)).Single(), 30, invoice: starts, date: new DateOnly(2026, 11, 3), invoiceLine: 1);
        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());
        await NewOrderAsync(f with { Number = f.Number[..^1] + "3" }, 10, 5m);
        await TypeAsync((await LinesAsync(f.Number[..^1] + "3")).Single(), 10, invoice: starts, date: new DateOnly(2026, 11, 4), invoiceLine: 2);
        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        var typed = starts[..4]; // "0AB1" — part of the number, with its 0 in front
        var found = await AsAsync(s => s.Get<SalesDeliveryDirectory>().SuggestInvoicesAsync($" {typed} ", 200));
        var mine = found.Where(b => b.InvoiceNo == starts || b.InvoiceNo == inside).ToList();
        Assert.Equal([starts, inside], mine.Select(b => b.InvoiceNo));
        var bill = mine[0];
        Assert.Equal((new DateOnly(2026, 11, 4), 2, 110m, "ร้านส่งของ"), (bill.DeliveryDate, bill.Lines, bill.Amount, bill.CustomerName));
        Assert.Equal((1, 400m), (mine[1].Lines, mine[1].Amount));
        Assert.DoesNotContain(found, b => !b.InvoiceNo.Contains(typed));

        Assert.Equal(2, (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(InvoiceNo: bill.InvoiceNo)))).Count);
        Assert.Empty(await AsAsync(s => s.Get<SalesDeliveryDirectory>().SuggestInvoicesAsync(" ", 20)));
        Assert.Empty(await AsAsync(s => s.Get<SalesDeliveryDirectory>().SuggestInvoicesAsync(core[1..] + "ZZ", 20)));
    }

    [Fact] // แก้ไข 16/12/2569: แสดงทั้งหมด — every bill, the latest วันที่ส่ง first, 50 at a time, with how many there are
    public async Task Show_all_lists_every_bill_the_latest_delivery_first_with_the_total()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var bill = "S" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await TypeAsync((await LinesAsync(f.Number)).Single(), 40, invoice: bill, date: new DateOnly(2599, 12, 31));
        await AsAsync(s => s.Get<SalesDeliveryRegistry>().SaveAsync());

        var all = await AsAsync(s => s.Get<SalesDeliveryDirectory>().InvoicePageAsync(null, 5));
        Assert.True(all.Total >= 1 && all.Items.Count == Math.Min(5, all.Total));
        Assert.Equal(bill, all.Items[0].InvoiceNo); // dated furthest ahead: first
        Assert.Equal(all.Items.OrderByDescending(b => b.DeliveryDate).Select(b => b.DeliveryDate), all.Items.Select(b => b.DeliveryDate));

        var typed = await AsAsync(s => s.Get<SalesDeliveryDirectory>().InvoicePageAsync(bill[1..5], 50));
        Assert.Equal((1, bill), (typed.Total, typed.Items.Single().InvoiceNo));
    }

    private Task<Lockte.SharedKernel.ServiceResult> AddDeliveryAsync(DeliveryLineDto line, decimal quantity, string? invoice = "0118460", string? lot = null, int? invoiceLine = 1, decimal? boxes = null)
        => AsAsync(s => s.Get<SalesDeliveryEditor>().AddAsync(new DeliveryAdd(line.LineId, line.RowVersion, new DateOnly(2026, 12, 14), invoice, invoiceLine, lot, quantity, boxes)));

    [Fact] // แก้ไข 21/12/2569 เพิ่มรายการส่ง: a part delivery keyed on the edit screen — the delivery has the order's customer, product and price; the backorder is ค้าง − ส่ง
    public async Task A_delivery_added_on_the_edit_screen_takes_the_order_and_lowers_the_backorder()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var line = (await LinesAsync(f.Number)).Single();

        var result = await AddDeliveryAsync(line, 40, invoice: "0118460", lot: "ab9", invoiceLine: 3, boxes: 2);

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        var delivery = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(InvoiceNo: "0118460", OrderNo: f.Number)))).Single();
        Assert.Equal((40m, 400m, false, "AB9", 2m, 3, 10m, new DateOnly(2026, 12, 14), "สินค้าส่งของ"),
            (delivery.Quantity, delivery.Amount, delivery.Complete, delivery.Lot, delivery.Boxes, delivery.InvoiceLine, delivery.UnitPrice, delivery.DeliveryDate, delivery.ProductName));
        Assert.Equal(f.Number, delivery.OrderNo);
        var left = (await LinesAsync(f.Number)).Single();
        Assert.Equal(60m, left.OutstandingQuantity);
    }

    [Fact] // sent in full from the edit screen: the line and the order leave the backorder, the delivery stays — as "บันทึก" of บันทึกการส่งของ
    public async Task A_delivery_added_in_full_closes_the_line_and_the_order()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var line = (await LinesAsync(f.Number)).Single();

        Assert.True((await AddDeliveryAsync(line, 100)).Succeeded);

        Assert.Empty(await LinesAsync(f.Number));
        var delivery = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Single();
        Assert.True(delivery.Complete);
    }

    [Fact] // the bill and the quantity are required; nothing is recorded when refused
    public async Task A_delivery_without_a_bill_or_a_quantity_is_refused_and_changes_nothing()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var line = (await LinesAsync(f.Number)).Single();

        var noBill = await AddDeliveryAsync(line, 10, invoice: " ");
        var zero = await AddDeliveryAsync(line, 0);
        var longBill = await AddDeliveryAsync(line, 10, invoice: new string('9', SalesDeliveryRegistry.InvoiceNoLength + 1));

        Assert.False(noBill.Succeeded);
        Assert.False(zero.Succeeded);
        Assert.False(longBill.Succeeded);
        Assert.Empty(await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number))));
        Assert.Equal(100m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);
    }

    [Fact] // the line as the screen loaded it: another delivery in between is a conflict, not a double cut of the backorder
    public async Task A_delivery_added_on_a_stale_line_is_a_conflict()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var stale = (await LinesAsync(f.Number)).Single();
        Assert.True((await AddDeliveryAsync(stale, 30)).Succeeded);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AddDeliveryAsync(stale, 30));

        Assert.Equal(70m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);
    }

    // ---------- คีย์รายการส่งของเอง (แก้ไข 25/12/2569) ----------

    private Task<Lockte.SharedKernel.ServiceResult> AddManyAsync(params DeliveryAdd[] rows) => AsAsync(s => s.Get<SalesDeliveryEditor>().AddManyAsync(rows));

    private static DeliveryAdd Row(DeliveryLineDto line, decimal quantity, int invoiceLine = 1, string? lot = null)
        => new(line.LineId, line.RowVersion, new DateOnly(2026, 12, 25), "0118557", invoiceLine, lot, quantity, null);

    [Fact] // two orders, and the same line on two rows (two lots): every row is a delivery and each cuts the backorder
    public async Task Several_deliveries_keyed_together_are_all_recorded()
    {
        var first = await NewSetupAsync();
        var second = await NewSetupAsync();
        await NewOrderAsync(first, 100, 10m);
        await NewOrderAsync(second, 50, 10m);
        var a = (await LinesAsync(first.Number)).Single();
        var b = (await LinesAsync(second.Number)).Single();

        var result = await AddManyAsync(Row(a, 30, 1, "l1"), Row(a, 20, 2, "l2"), Row(b, 50, 3));

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        Assert.Equal(50m, (await LinesAsync(first.Number)).Single().OutstandingQuantity);
        Assert.Empty(await LinesAsync(second.Number));
        Assert.Equal(2, (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: first.Number)))).Count);
    }

    [Fact] // all or none: a refused row, or a line someone else cut meanwhile, leaves nothing recorded
    public async Task One_bad_row_records_none_of_them()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var line = (await LinesAsync(f.Number)).Single();

        var refused = await AddManyAsync(Row(line, 30), Row(line, 0, 2));

        Assert.False(refused.Succeeded);
        Assert.StartsWith("แถว 2:", refused.Errors.Single());
        Assert.Equal(100m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);

        Assert.True((await AddManyAsync(Row(line, 10))).Succeeded);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AddManyAsync(Row(line, 10)));
        Assert.Equal(90m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);
    }

    [Fact] // แก้ไข 25/12/2569: an ORDER sent in full says so, with the bill and the day — not just "ไม่พบ"
    public async Task An_order_already_sent_says_which_bill_it_went_on()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        Task<string> Why(int line) => AsAsync(s => s.Get<SalesDeliveryDirectory>().NoBackorderReasonAsync(f.Number, line));
        Assert.Equal($"ORDER {f.Number} ไม่มีลำดับ 9 ค้างส่ง (ลำดับที่ค้างส่ง: 1)", await Why(9));

        Assert.True((await AddManyAsync(Row((await LinesAsync(f.Number)).Single(), 100))).Succeeded);

        Assert.Equal($"ORDER {f.Number} ส่งครบแล้ว — บิล 0118557 วันที่ 25/12/2569", await Why(1));
        Assert.Equal("ไม่พบ ORDER 00-00-0000 ที่ยังค้างส่ง", await AsAsync(s => s.Get<SalesDeliveryDirectory>().NoBackorderReasonAsync("00-00-0000", 1)));
    }

    [Fact] // แก้ไข 25/12/2569: typed whole on the edit screen — no backorder is looked at or cut; ลำดับ goes on from the ORDER's last
    public async Task A_delivery_keyed_whole_is_added_after_the_bill_and_leaves_the_order_alone()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        Assert.True((await AddManyAsync(Row((await LinesAsync(f.Number)).Single(), 40))).Succeeded);
        FreeDelivery Typed(decimal quantity, int invoiceLine) => new(new DateOnly(2026, 12, 26), "0118557", invoiceLine, f.Number, f.Customer, "ชื่อที่พิมพ์เอง",
            f.Product, null, null, 23m, quantity, null, "x1");

        var result = await AsAsync(s => s.Get<SalesDeliveryEditor>().AddFreeAsync([Typed(20, 2), Typed(500, 3)]));

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        var added = (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Where(d => d.Lot == "X1").OrderBy(d => d.LineNo).ToList();
        Assert.Equal([2, 3], added.Select(d => d.LineNo));
        Assert.Equal((20m, 460m, "ชื่อที่พิมพ์เอง", "สินค้าส่งของ", "คู่", new DateOnly(2026, 10, 17)),
            (added[0].Quantity, added[0].Amount, added[0].CustomerName, added[0].ProductName, added[0].Unit, added[0].OrderDate));
        Assert.Equal(60m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);

        var refused = await AsAsync(s => s.Get<SalesDeliveryEditor>().AddFreeAsync([Typed(1, 4), Typed(0, 5)]));
        Assert.False(refused.Succeeded);
        Assert.StartsWith("แถว 2:", refused.Errors.Single());
        Assert.Equal(3, (await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)))).Count);
    }

    [Fact] // แก้ไข 25/12/2569: on คีย์รายการส่งของเอง a row with no backorder line is keyed whole, saved with the cut rows — all or none
    public async Task Cut_rows_and_rows_keyed_whole_are_saved_together()
    {
        var f = await NewSetupAsync();
        await NewOrderAsync(f, 100, 10m);
        var line = (await LinesAsync(f.Number)).Single();
        KeyedDelivery Free(decimal quantity, int lineNo) => new(null, new FreeDelivery(new DateOnly(2026, 12, 25), "0118557", 2, f.Number, f.Customer, null,
            f.Product, null, null, 23m, quantity, null, null, lineNo));
        Task<ServiceResult> Save(params KeyedDelivery[] rows) => AsAsync(s => s.Get<SalesDeliveryEditor>().AddKeyedAsync(rows));

        var refused = await Save(new KeyedDelivery(Row(line, 40)), Free(0, 3));
        Assert.False(refused.Succeeded);
        Assert.StartsWith("แถว 2: จำนวนส่ง", refused.Errors.Single());
        Assert.Equal(100m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);

        var saved = await Save(new KeyedDelivery(Row(line, 40)), Free(5, 3), Free(6, 3));

        Assert.True(saved.Succeeded, string.Join(" ", saved.Errors));
        var all = await AsAsync(s => s.Get<SalesDeliveryDirectory>().SearchAsync(new DeliverySearch(OrderNo: f.Number)));
        Assert.Equal([1, 3, 4], all.Select(d => d.LineNo).OrderBy(n => n)); // the typed ลำดับ is kept while free
        Assert.Equal(60m, (await LinesAsync(f.Number)).Single().OutstandingQuantity);
        var shop = await AsAsync(s => s.Get<SalesDeliveryDirectory>().OrderShopAsync(f.Number));
        Assert.Equal(f.Customer, shop!.Value.CustomerId);
    }

    [Fact] // ใหม่ 25/12/2569: ORDER แยกตามเขต — by the first part of the number, with the latest of the year and the progress
    public async Task The_board_shows_each_territory_with_its_latest_number()
    {
        var setup = await NewSetupAsync();
        var f = setup with { Number = $"{Random.Shared.Next(20, 99)}-69-{Random.Shared.Next(1, 9999):0000}" }; // the board only reads SS-YY-NNNN
        await NewOrderAsync(f, 100, 10m);
        Task<OrderBoard> Board() => AsAsync(s => s.Get<SalesOrderBoard>().GetAsync(new DateOnly(2026, 10, 17)));

        var row = (await Board()).Orders.Single(o => o.OrderNo == f.Number);
        Assert.Equal((OrderProgress.Waiting, 1000m, 1000m, 1), (row.Progress, row.Amount, row.OutstandingAmount, row.Lines));

        Assert.True((await AddManyAsync(Row((await LinesAsync(f.Number)).Single(), 40))).Succeeded);
        var board = await Board();
        row = board.Orders.Single(o => o.OrderNo == f.Number);
        Assert.Equal((OrderProgress.Partial, 600m), (row.Progress, row.OutstandingAmount));
        var territory = board.Territories.Single(t => t.Code == row.TerritoryCode);
        Assert.Equal(board.Orders.Where(o => o.TerritoryCode == row.TerritoryCode).Max(o => o.OrderNo), territory.LatestNumber);
        Assert.Equal(board.Year, f.Number.Split('-')[1]);
    }
}
