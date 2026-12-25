using System.Text.RegularExpressions;
using Lockte.Sales.Data;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Sales;

public enum OrderProgress
{
    Waiting,
    Partial,
    Done,
}

/// <summary>One ORDER of the board: <see cref="Amount"/> is the value ordered, <see cref="OutstandingAmount"/> what is still to send.</summary>
public sealed record OrderBoardRow(
    string TerritoryCode, int Running, string OrderNo, DateOnly OrderDate, string CustomerName, DateOnly? DueDate, int Lines, decimal Amount,
    decimal OutstandingAmount, OrderProgress Progress);

/// <summary>A เขต of the board with its latest number of the year; <see cref="NextNumber"/> is only given for the current year.</summary>
public sealed record OrderBoardTerritory(string Code, string Name, int Orders, int Open, decimal OutstandingAmount, string LatestNumber, string? NextNumber);

public sealed record OrderBoard(IReadOnlyList<string> Years, string Year, IReadOnlyList<OrderBoardTerritory> Territories, IReadOnlyList<OrderBoardRow> Orders);

/// <summary>
/// ORDER แยกตามเขต (เมนู 2 ข้อ 9, ใหม่ 25/12/2569): read-only. An order belongs to the เขต of the first part of its number
/// (<c>SS-YY-NNNN</c>, what the numbering counts), not to its SalesTerritoryId. Numbers of another form are not on it.
/// </summary>
public sealed partial class SalesOrderBoard(SalesDbContext db)
{
    [GeneratedRegex(@"^([0-9]{2})-([0-9]{2})-([0-9]{4})$")]
    private static partial Regex Number();

    public async Task<OrderBoard> GetAsync(DateOnly today, string? year = null)
    {
        var current = SalesOrderRules.YearPart(today);
        var numbers = await db.SalesOrders.AsNoTracking().Select(o => o.OrderNo).ToListAsync();
        var years = numbers.Select(n => Number().Match(n)).Where(m => m.Success).Select(m => m.Groups[2].Value)
            .Append(current).Distinct().OrderByDescending(y => y, StringComparer.Ordinal).ToList();
        year ??= current;

        var middle = $"-{year}-";
        var found = await db.SalesOrders.AsNoTracking().Where(o => o.OrderNo.Contains(middle))
            .Select(o => new
            {
                o.OrderNo, o.OrderDate, o.CustomerName, o.DeliveryDate, Lines = o.Lines.Count(),
                Amount = o.Lines.Sum(l => l.ReceivedAmount ?? l.OutstandingAmount ?? 0),
                Outstanding = o.Lines.Sum(l => l.OutstandingAmount ?? 0),
                Open = o.Lines.Any(l => l.OutstandingQuantity > 0),
                Sent = db.Deliveries.Any(d => d.OrderNo == o.OrderNo),
            })
            .ToListAsync();
        var orders = found.Select(o => (Order: o, Match: Number().Match(o.OrderNo))).Where(x => x.Match.Success && x.Match.Groups[2].Value == year)
            .Select(x => new OrderBoardRow(x.Match.Groups[1].Value, int.Parse(x.Match.Groups[3].Value), x.Order.OrderNo, x.Order.OrderDate, x.Order.CustomerName,
                x.Order.DeliveryDate, x.Order.Lines, x.Order.Amount, x.Order.Outstanding,
                !x.Order.Open ? OrderProgress.Done : x.Order.Sent ? OrderProgress.Partial : OrderProgress.Waiting))
            .OrderByDescending(o => o.OrderNo, StringComparer.Ordinal).ToList();

        var names = (await db.SalesTerritories.AsNoTracking().Select(t => new { t.Code, t.Name }).ToListAsync())
            .ToDictionary(t => t.Code, t => t.Name, StringComparer.OrdinalIgnoreCase);
        var territories = orders.GroupBy(o => o.TerritoryCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var last = g.Max(o => o.Running);
            return new OrderBoardTerritory(g.Key, names.GetValueOrDefault(g.Key) ?? "", g.Count(), g.Count(o => o.Progress != OrderProgress.Done),
                g.Sum(o => o.OutstandingAmount), $"{g.Key}-{year}-{last:0000}", year == current && last < 9999 ? $"{g.Key}-{year}-{last + 1:0000}" : null);
        }).ToList();
        return new OrderBoard(years, year, territories, orders);
    }
}
