using Lockte.SharedKernel;
using Lockte.SharedKernel.Persistence;
using Lockte.Sales.Data;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Sales;

public sealed record SalesOrderLineDto(
    int Id,
    int LineNo,
    int ProductId,
    string? ProductCode,
    string ProductName,
    string? Unit,
    decimal? UnitPrice,
    decimal? ReceivedQuantity,
    decimal? ReceivedAmount,
    decimal OutstandingQuantity,
    decimal? OutstandingAmount,
    byte[] RowVersion);

public sealed record SalesOrderDto(
    int Id,
    string OrderNo,
    string? OriginalNo,
    DateOnly OrderDate,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    int? SalesTerritoryId,
    string? SalesTerritoryCode,
    DateOnly? DeliveryDate,
    string? PaymentTerms,
    string? Remark,
    DateTimeOffset? RecordedAt,
    IReadOnlyList<SalesOrderLineDto> Lines,
    byte[] RowVersion)
{
    /// <summary>The order is in ประวัติการรับ ORDER (the "พิมพ์" button was used, AC-22).</summary>
    public bool InHistory => RecordedAt is not null;

    /// <summary>ยอดรวม = Σ มูลค่าบรรทัดที่รับ (AC-03).</summary>
    public decimal TotalReceivedAmount => Lines.Sum(l => l.ReceivedAmount ?? 0);

    public decimal TotalOutstandingAmount => Lines.Sum(l => l.OutstandingAmount ?? 0);
}

/// <summary>A line of the printed SALE ORDER (RPT-01): the ค้างส่ง values.</summary>
public sealed record SalesOrderPrintLine(int LineNo, string? ProductCode, string ProductName, string? Unit, decimal Quantity, decimal? UnitPrice, decimal? Amount);

/// <summary>
/// The data of the printed ใบ SALE ORDER (RPT-01): the head and the lines still ค้างส่ง in line order — the legacy printed from
/// T-ODD, so a line delivered in full is not on it and an order with none cannot be printed again. <see cref="Total"/> = Σ จำนวนเงิน.
/// </summary>
public sealed record SalesOrderPrint(
    int Id,
    string OrderNo,
    DateOnly OrderDate,
    string CustomerCode,
    string CustomerName,
    string? PaymentTerms,
    string? SalesTerritoryCode,
    string? Remark,
    IReadOnlyList<SalesOrderPrintLine> Lines)
{
    public decimal Total => Lines.Sum(l => l.Amount ?? 0);
}

/// <summary>
/// A line the customer ordered before, shown on ORDER ใหม่ when the customer is chosen (UAT 2026-11-24) so a line can be copied
/// into the new order. <see cref="Quantity"/> is the quantity ordered (รับ; ค้างส่ง for an order not in the history yet).
/// </summary>
public sealed record CustomerOrderHistoryLine(
    int OrderId,
    string OrderNo,
    DateOnly OrderDate,
    int LineNo,
    int ProductId,
    string? ProductCode,
    string ProductName,
    string? Unit,
    decimal? Quantity,
    decimal? UnitPrice);

/// <summary>What choosing a customer fills into the head of an ORDER (BR-002): the copied name, its เขตการขาย, เงื่อนไขการชำระเงิน and หมายเหตุ.</summary>
public sealed record OrderDefaults(string CustomerName, int? SalesTerritoryId, string? PaymentTerms, string? Remark);

/// <summary>
/// The public, read-only face of ORDER (ADR 0002) for the screens and reports of the sales program: the head with its lines,
/// the next number, and what the head starts with. Writes go through <see cref="SalesOrderRegistry"/>.
/// </summary>
public sealed class SalesOrderDirectory(SalesDbContext db, IProductLookup? products = null)
{
    /// <summary>
    /// BR-001: the next เลขที่ ORDER of a เขตการขาย — the largest <c>SS-YY-NNNN</c> of the year of <paramref name="today"/> plus
    /// one; the first of a new year is <c>0001</c>; null when the territory has no number yet (the user types the first).
    /// The number is not reserved: a number used meanwhile is refused on save (#28).
    /// </summary>
    public Task<string?> ProposeNumberAsync(string territoryCode, DateOnly today) => SalesOrderNumbering.ProposeAsync(db, territoryCode, today);

    public async Task<SalesOrderDto?> GetAsync(int id)
        => await Query().FirstOrDefaultAsync(o => o.Id == id) is { } order ? await ToDtoAsync(order) : null;

    public async Task<SalesOrderDto?> FindByNumberAsync(string orderNo)
    {
        var number = orderNo.Trim();
        return await Query().FirstOrDefaultAsync(o => o.OrderNo == number) is { } order ? await ToDtoAsync(order) : null;
    }

    /// <summary>
    /// The orders SCR-06 offers to edit: the ones with a ค้างส่ง line (ODD2/ODD4/ODD6) or in the history (ODD8), found by
    /// part of the number, the date or the customer; by number. <see cref="SalesOrderListItem.Amount"/> is the total of the side.
    /// </summary>
    public async Task<IReadOnlyList<SalesOrderListItem>> SearchAsync(SalesOrderSearch search, int max = 200)
    {
        var number = search.OrderNo?.Trim();
        var query = db.SalesOrders.AsNoTracking().Where(o => search.Side == OrderSide.Outstanding
            ? o.Lines.Any(l => l.OutstandingQuantity != 0) : o.Lines.Any(l => l.ReceivedQuantity != null));
        if (!string.IsNullOrEmpty(number)) query = query.Where(o => o.OrderNo.Contains(number));
        if (search.Date is { } date) query = query.Where(o => o.OrderDate == date);
        if (search.CustomerId is { } customer) query = query.Where(o => o.CustomerId == customer);
        return await query.OrderBy(o => o.OrderNo).Take(max).Select(o => new SalesOrderListItem(o.Id, o.OrderNo, o.OrderDate, o.Customer.Code, o.CustomerName,
            search.Side == OrderSide.Outstanding ? o.Lines.Count(l => l.OutstandingQuantity != 0) : o.Lines.Count(l => l.ReceivedQuantity != null),
            search.Side == OrderSide.Outstanding ? o.Lines.Sum(l => l.OutstandingAmount ?? 0) : o.Lines.Sum(l => l.ReceivedAmount ?? 0))).ToListAsync();
    }

    /// <summary>
    /// ช่องค้นเลขที่ ORDER (แก้ไข 16/12/2569): the orders of one side (or every order when <paramref name="side"/> is null) whose number
    /// contains <paramref name="number"/> — the ones that start with it first, then the newest number — or, with no number, every
    /// one, newest first (วันที่ ORDER, then เลขที่); the first <paramref name="take"/> and how many there are.
    /// </summary>
    public async Task<PagedResult<SalesOrderListItem>> SearchPageAsync(OrderSide? side, string? number, int take, OrderListScope scope,
        OrderListSort sort = OrderListSort.Default, bool descending = false)
    {
        if (scope == OrderListScope.Live) return await LivePageAsync(side, number, take, sort, descending);
        var typed = number?.Trim();
        var deleted = await DeletedAsync(string.IsNullOrEmpty(typed) ? null : typed);
        if (scope == OrderListScope.DeletedOnly)
            return new PagedResult<SalesOrderListItem>(Sorted(deleted, typed, sort, descending).Take(take).ToList(), deleted.Count);
        var live = await LivePageAsync(side, number, take, sort, descending);
        // both lists are in the page's order: the first `take` of the two together
        return new PagedResult<SalesOrderListItem>(Sorted(live.Items.Concat(deleted), typed, sort, descending).Take(take).ToList(), live.Total + deleted.Count);
    }

    /// <summary>
    /// The orders that were deleted (23/12/2569), from the history of the ORDER table: the head it had, and the lines that went
    /// with it in the same save (their count and value). Newest date first. Not the ones the data migration removed.
    /// </summary>
    private async Task<List<SalesOrderListItem>> DeletedAsync(string? typed)
    {
        var orders = db.Set<HistoryRecord>().AsNoTracking()
            .Where(h => h.Table == "ORDER" && h.Action == HistoryActions.Deleted && h.UserName != "migration" && h.ChangeSet != null);
        if (typed is not null) orders = orders.Where(h => h.RowKey!.Contains(typed));
        var rows = await orders.ToListAsync();
        if (rows.Count == 0) return [];
        var sets = rows.Select(r => r.ChangeSet!.Value).Distinct().ToList();
        var lineRows = await db.Set<HistoryRecord>().AsNoTracking()
            .Where(h => h.Table == "บรรทัด ORDER" && h.Action == HistoryActions.Deleted && h.ChangeSet != null && sets.Contains(h.ChangeSet.Value)).ToListAsync();
        var customerIds = rows.Where(r => r.Column == "ลูกค้า" && int.TryParse(r.OldValue, out _)).Select(r => int.Parse(r.OldValue!)).Distinct().ToList();
        var codes = await db.Customers.AsNoTracking().Where(c => customerIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Code);
        var result = new List<SalesOrderListItem>();
        foreach (var set in rows.GroupBy(r => r.ChangeSet!.Value))
        {
            string? Old(string column) => set.FirstOrDefault(r => r.Column == column)?.OldValue;
            var no = set.First().RowKey ?? Old("เลขที่ ORDER") ?? "";
            var date = DateOnly.TryParse(Old("วันที่"), System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : DateOnly.MinValue;
            var code = int.TryParse(Old("ลูกค้า"), out var customerId) && codes.TryGetValue(customerId, out var c) ? c : "";
            var mine = lineRows.Where(l => l.ChangeSet == set.Key).ToList();
            var count = mine.Select(l => l.RowKey).Distinct().Count();
            var amount = mine.GroupBy(l => l.RowKey).Sum(g => Money(g.FirstOrDefault(l => l.Column == "มูลค่าที่รับ")?.OldValue)
                ?? Money(g.FirstOrDefault(l => l.Column == "มูลค่าค้างส่ง")?.OldValue) ?? 0);
            var first = set.First();
            result.Add(new SalesOrderListItem(0, no, date, code, Old("ชื่อลูกค้า") ?? "", count, amount, first.UserName, first.At));
        }
        return result;
    }

    /// <summary>The page's order for items held in memory: the heading clicked, else newest date first (or, with a number typed, the ones that start with it first).</summary>
    private static IEnumerable<SalesOrderListItem> Sorted(IEnumerable<SalesOrderListItem> items, string? typed, OrderListSort sort, bool descending)
    {
        if (sort == OrderListSort.Default)
            return string.IsNullOrEmpty(typed)
                ? items.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderNo)
                : items.OrderBy(o => o.OrderNo.StartsWith(typed) ? 0 : 1).ThenByDescending(o => o.OrderNo);
        var ordered = sort switch
        {
            OrderListSort.OrderNo => descending ? items.OrderByDescending(o => o.OrderNo) : items.OrderBy(o => o.OrderNo),
            OrderListSort.OrderDate => descending ? items.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderNo) : items.OrderBy(o => o.OrderDate).ThenBy(o => o.OrderNo),
            _ => descending ? items.OrderByDescending(o => o.CustomerCode).ThenByDescending(o => o.CustomerName).ThenByDescending(o => o.OrderNo)
                : items.OrderBy(o => o.CustomerCode).ThenBy(o => o.CustomerName).ThenBy(o => o.OrderNo),
        };
        return ordered;
    }

    private static decimal? Money(string? text)
        => decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : null;

    public Task<PagedResult<SalesOrderListItem>> SearchPageAsync(OrderSide? side, string? number, int take) => LivePageAsync(side, number, take, OrderListSort.Default, false);

    private async Task<PagedResult<SalesOrderListItem>> LivePageAsync(OrderSide? side, string? number, int take, OrderListSort sort, bool descending)
    {
        var typed = number?.Trim();
        var query = db.SalesOrders.AsNoTracking().AsQueryable();
        if (side == OrderSide.Outstanding) query = query.Where(o => o.Lines.Any(l => l.OutstandingQuantity != 0));
        else if (side == OrderSide.History) query = query.Where(o => o.Lines.Any(l => l.ReceivedQuantity != null));
        if (!string.IsNullOrEmpty(typed)) query = query.Where(o => o.OrderNo.Contains(typed));
        var total = await query.CountAsync();
        var ordered = sort switch
        {
            OrderListSort.OrderNo => descending ? query.OrderByDescending(o => o.OrderNo) : query.OrderBy(o => o.OrderNo),
            OrderListSort.OrderDate => descending ? query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderNo) : query.OrderBy(o => o.OrderDate).ThenBy(o => o.OrderNo),
            OrderListSort.Customer => descending ? query.OrderByDescending(o => o.Customer.Code).ThenByDescending(o => o.CustomerName).ThenByDescending(o => o.OrderNo)
                : query.OrderBy(o => o.Customer.Code).ThenBy(o => o.CustomerName).ThenBy(o => o.OrderNo),
            _ => string.IsNullOrEmpty(typed)
                ? query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderNo)
                : query.OrderBy(o => o.OrderNo.StartsWith(typed) ? 0 : 1).ThenByDescending(o => o.OrderNo),
        };
        var items = await ordered.Take(take).Select(o => new SalesOrderListItem(o.Id, o.OrderNo, o.OrderDate, o.Customer.Code, o.CustomerName,
            side == OrderSide.Outstanding ? o.Lines.Count(l => l.OutstandingQuantity != 0) : side == OrderSide.History ? o.Lines.Count(l => l.ReceivedQuantity != null) : o.Lines.Count,
            side == OrderSide.Outstanding ? o.Lines.Sum(l => l.OutstandingAmount ?? 0) : side == OrderSide.History ? o.Lines.Sum(l => l.ReceivedAmount ?? 0)
                : o.Lines.Sum(l => l.ReceivedAmount ?? l.OutstandingAmount ?? 0))).ToListAsync();
        return new PagedResult<SalesOrderListItem>(items, total);
    }

    public async Task<bool> NumberExistsAsync(string orderNo) => await db.SalesOrders.AnyAsync(o => o.OrderNo == orderNo.Trim());

    /// <summary>
    /// ORDER เก่า (แก้ไข 12/12/2569): the orders whose number contains what was typed so far — the ones that start with it first —
    /// so the user sees what is already there without typing the whole number. Every order, whichever side it is on.
    /// </summary>
    public async Task<IReadOnlyList<SalesOrderListItem>> SuggestByNumberAsync(string? text, int max = 20)
    {
        var typed = text?.Trim();
        if (string.IsNullOrEmpty(typed)) return [];
        return await db.SalesOrders.AsNoTracking().Where(o => o.OrderNo.Contains(typed))
            .OrderBy(o => o.OrderNo.StartsWith(typed) ? 0 : 1).ThenByDescending(o => o.OrderNo).Take(max)
            .Select(o => new SalesOrderListItem(o.Id, o.OrderNo, o.OrderDate, o.Customer.Code, o.CustomerName, o.Lines.Count,
                o.Lines.Sum(l => l.ReceivedAmount ?? l.OutstandingAmount ?? 0))).ToListAsync();
    }

    /// <summary>The order with exactly this number, or null (ORDER เก่า: a number typed that is already used shows that order).</summary>
    public async Task<SalesOrderDto?> GetByNumberAsync(string orderNo)
    {
        var number = orderNo.Trim();
        if (number.Length == 0) return null;
        var id = await db.SalesOrders.Where(o => o.OrderNo == number).Select(o => (int?)o.Id).FirstOrDefaultAsync();
        return id is { } found ? await GetAsync(found) : null;
    }

    /// <summary>
    /// What RPT-01 prints for an order: its ค้างส่ง lines (null when none is left — nothing to print, as before, ⚠ RPT-01).
    /// </summary>
    public async Task<SalesOrderPrint?> GetPrintAsync(int id)
    {
        var order = await GetAsync(id);
        var lines = order?.Lines.Where(l => l.OutstandingQuantity != 0).ToList();
        if (order is null || lines is not { Count: > 0 }) return null;
        return new SalesOrderPrint(order.Id, order.OrderNo, order.OrderDate, order.CustomerCode, order.CustomerName, order.PaymentTerms, order.SalesTerritoryCode,
            order.Remark, lines.Select(l => new SalesOrderPrintLine(l.LineNo, l.ProductCode, l.ProductName, l.Unit, l.OutstandingQuantity, l.UnitPrice, l.OutstandingAmount)).ToList());
    }

    /// <summary>The head's starting values for a customer (BR-002); null when there is no such customer.</summary>
    public async Task<OrderDefaults?> DefaultsForCustomerAsync(int customerId)
        => await db.Customers.AsNoTracking().Where(c => c.Id == customerId)
            .Select(c => new { c.Name, c.SalesTerritoryId, c.CreditDays, c.Remark }).FirstOrDefaultAsync() is { } c
            ? new OrderDefaults(c.Name, c.SalesTerritoryId, c.CreditDays is null ? null : CreditTerm.Format(c.CreditDays), c.Remark)
            : null;

    /// <summary>
    /// The customer's last <paramref name="max"/> order lines, newest order first (date, then number), lines in order — whatever
    /// the order's state (in the history, ค้างส่ง, delivered).
    /// </summary>
    public async Task<IReadOnlyList<CustomerOrderHistoryLine>> RecentLinesForCustomerAsync(int customerId, int max = 20)
    {
        var rows = await db.SalesOrders.AsNoTracking().Where(o => o.CustomerId == customerId)
            .SelectMany(o => o.Lines, (o, l) => new
            {
                OrderId = o.Id, o.OrderNo, o.OrderDate, l.LineNo, l.ProductId, l.ProductName, l.Unit,
                Quantity = l.ReceivedQuantity ?? (decimal?)l.OutstandingQuantity, l.UnitPrice,
            })
            .OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.OrderNo).ThenBy(x => x.LineNo)
            .Take(max).ToListAsync();
        var codes = new Dictionary<int, string?>();
        foreach (var id in rows.Select(r => r.ProductId).Distinct())
            codes[id] = products is null ? null : (await products.FindAsync(id))?.Code;
        return rows.Select(r => new CustomerOrderHistoryLine(r.OrderId, r.OrderNo, r.OrderDate, r.LineNo, r.ProductId, codes[r.ProductId],
            r.ProductName, r.Unit, r.Quantity, r.UnitPrice)).ToList();
    }

    private IQueryable<SalesOrder> Query()
        => db.SalesOrders.AsNoTracking().AsSplitQuery().Include(o => o.Customer).Include(o => o.SalesTerritory).Include(o => o.Lines);

    private async Task<SalesOrderDto> ToDtoAsync(SalesOrder o)
    {
        var codes = new Dictionary<int, string?>();
        foreach (var id in o.Lines.Select(l => l.ProductId).Distinct())
            codes[id] = products is null ? null : (await products.FindAsync(id))?.Code;
        return new SalesOrderDto(o.Id, o.OrderNo, o.OriginalNo, o.OrderDate, o.CustomerId, o.Customer.Code, o.CustomerName, o.SalesTerritoryId,
            o.SalesTerritory?.Code, o.DeliveryDate, o.PaymentTerms, o.Remark, o.RecordedAt,
            o.Lines.OrderBy(l => l.LineNo).Select(l => new SalesOrderLineDto(l.Id, l.LineNo, l.ProductId, codes[l.ProductId], l.ProductName, l.Unit,
                l.UnitPrice, l.ReceivedQuantity, l.ReceivedAmount, l.OutstandingQuantity, l.OutstandingAmount, l.RowVersion)).ToList(),
            o.RowVersion);
    }
}
