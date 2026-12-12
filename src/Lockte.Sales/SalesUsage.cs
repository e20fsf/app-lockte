using Lockte.Sales.Data;
using Lockte.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Sales;

/// <summary>หน้าต่างเลือกลูกค้า/สินค้า (แก้ไข 12/12/2569): how often each customer and product is on an ORDER (<see cref="Usage"/>), by Id.</summary>
public sealed class SalesUsage(SalesDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyDictionary<int, Usage>> CustomersAsync()
    {
        var since = Usage.Since(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        return (await db.SalesOrders.AsNoTracking().GroupBy(o => o.CustomerId)
                .Select(g => new { g.Key, Count = g.Count(o => o.OrderDate >= since), Last = g.Max(o => (DateOnly?)o.OrderDate) }).ToListAsync())
            .ToDictionary(r => r.Key, r => new Usage(r.Count, r.Last));
    }

    public async Task<IReadOnlyDictionary<int, Usage>> ProductsAsync()
    {
        var since = Usage.Since(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        return (await db.SalesOrderLines.AsNoTracking().GroupBy(l => l.ProductId)
                .Select(g => new
                {
                    g.Key,
                    Count = g.Count(l => l.SalesOrder.OrderDate >= since),
                    Last = g.Max(l => (DateOnly?)l.SalesOrder.OrderDate),
                }).ToListAsync())
            .ToDictionary(r => r.Key, r => new Usage(r.Count, r.Last));
    }
}
