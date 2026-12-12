using Lockte.Purch.Data;
using Lockte.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Purch;

/// <summary>หน้าต่างเลือกผู้ขาย/วัตถุดิบ (แก้ไข 12/12/2569): how often each supplier and material is on a ใบสั่งซื้อ (<see cref="Usage"/>), by Id.</summary>
public sealed class PurchUsage(PurchDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyDictionary<int, Usage>> SuppliersAsync()
    {
        var since = Usage.Since(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        return (await db.PurchaseOrders.AsNoTracking().GroupBy(o => o.SupplierId)
                .Select(g => new { g.Key, Count = g.Count(o => o.OrderDate >= since), Last = g.Max(o => (DateOnly?)o.OrderDate) }).ToListAsync())
            .ToDictionary(r => r.Key, r => new Usage(r.Count, r.Last));
    }

    public async Task<IReadOnlyDictionary<int, Usage>> MaterialsAsync()
    {
        var since = Usage.Since(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        return (await db.PurchaseOrderLines.AsNoTracking().GroupBy(l => l.MaterialId)
                .Select(g => new
                {
                    g.Key,
                    Count = g.Count(l => l.PurchaseOrder!.OrderDate >= since),
                    Last = g.Max(l => (DateOnly?)l.PurchaseOrder!.OrderDate),
                }).ToListAsync())
            .ToDictionary(r => r.Key, r => new Usage(r.Count, r.Last));
    }
}
