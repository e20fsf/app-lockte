using Lockte.Sales.Data;
using Lockte.SharedKernel;
using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Sales;

/// <summary>What the store types on a line of the backorder before "บันทึก" (SCR-08): kept at once, processed with the others.</summary>
public sealed record PendingDeliveryInput(DateOnly? DeliveryDate, string? InvoiceNo, int? InvoiceLine, decimal? Quantity, string? Lot, decimal? Boxes);

/// <summary>What the "บันทึก" button did (BR-003): lines delivered in full, in part, and lines with a quantity of 0 (nothing delivered).</summary>
public sealed record DeliverySaveResult(int Complete, int Partial, int Zero)
{
    public int Total => Complete + Partial + Zero;
}

/// <summary>One delivery as the edit screen (SCR-09) and the reports read it.</summary>
public sealed record DeliveryDto(
    int Id,
    string OrderNo,
    DateOnly? OrderDate,
    int LineNo,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    int? SalesTerritoryId,
    int ProductId,
    string ProductName,
    string? Unit,
    decimal? UnitPrice,
    DateOnly? DueDate,
    DateOnly? DeliveryDate,
    string? InvoiceNo,
    int? InvoiceLine,
    string? Lot,
    decimal Quantity,
    decimal? Amount,
    decimal? Boxes,
    bool Complete,
    byte[] RowVersion);

/// <summary>The total row under the found deliveries: line count, quantity and value (blank value counts as 0).</summary>
public sealed record DeliveryTotal(int Lines, decimal Quantity, decimal Amount)
{
    public static DeliveryTotal Of(IEnumerable<DeliveryDto> deliveries)
    {
        var list = deliveries.ToList();
        return new(list.Count, list.Sum(d => d.Quantity), list.Sum(d => d.Amount ?? 0));
    }
}

/// <summary>A backorder line with what is typed on it for the delivery being recorded (SCR-08).</summary>
public sealed record DeliveryLineDto(
    int OrderId,
    string OrderNo,
    DateOnly OrderDate,
    string CustomerCode,
    string CustomerName,
    DateOnly? DueDate,
    int LineId,
    int LineNo,
    int ProductId,
    string? ProductCode,
    string ProductName,
    string? Unit,
    decimal? UnitPrice,
    decimal OutstandingQuantity,
    DateOnly? DeliveryDate,
    string? InvoiceNo,
    int? InvoiceLine,
    decimal? Quantity,
    decimal? Amount,
    string? Lot,
    decimal? Boxes,
    byte[] RowVersion);

/// <summary>An edit of a delivery (SCR-09 / BR-014): every field; <see cref="RowVersion"/> as the screen loaded it.</summary>
public sealed record DeliveryEdit(
    string OrderNo,
    DateOnly? OrderDate,
    int CustomerId,
    string? CustomerName,
    int? SalesTerritoryId,
    int ProductId,
    string? ProductName,
    string? Unit,
    decimal? UnitPrice,
    DateOnly? DueDate,
    DateOnly? DeliveryDate,
    string? InvoiceNo,
    int? InvoiceLine,
    string? Lot,
    decimal Quantity,
    decimal? Boxes,
    byte[] RowVersion);

/// <summary>
/// A delivery added on SCR-09 (แก้ไข 21/12/2569): the backorder line it is sent from (with its <see cref="LineRowVersion"/> as the screen loaded it),
/// the quantity and the details of the bill. The customer, product and price come from the order.
/// </summary>
public sealed record DeliveryAdd(int LineId, byte[] LineRowVersion, DateOnly? DeliveryDate, string? InvoiceNo, int? InvoiceLine, string? Lot, decimal Quantity, decimal? Boxes);

/// <summary>
/// A delivery keyed whole on the edit screen (แก้ไข 25/12/2569): no backorder line behind it — the user types the ORDER, the shop and the goods.
/// </summary>
public sealed record FreeDelivery(
    DateOnly? DeliveryDate, string? InvoiceNo, int? InvoiceLine, string? OrderNo, int CustomerId, string? CustomerName,
    int ProductId, string? ProductName, string? Unit, decimal? UnitPrice, decimal Quantity, decimal? Boxes, string? Lot, int? LineNo = null);

/// <summary>One row of คีย์รายการส่งของเอง: sent from a backorder line (<see cref="Cut"/>) or keyed whole (<see cref="Free"/>).</summary>
public sealed record KeyedDelivery(DeliveryAdd? Cut, FreeDelivery? Free = null);

/// <summary>How a delivery is found on SCR-09: by เลขที่บิล, เลขที่ ORDER or วันที่ส่ง.</summary>
public sealed record DeliverySearch(string? InvoiceNo = null, string? OrderNo = null, DateOnly? Date = null);

/// <summary>
/// A bill offered while its number is typed on SCR-09 (แก้ไข 14/12/2569): its last วันที่ส่ง, the customer (the first by code when
/// a bill has more than one — <paramref name="Customers"/> says how many), how many deliveries and their total value.
/// </summary>
public sealed record InvoiceSuggestion(string InvoiceNo, DateOnly? DeliveryDate, string CustomerCode, string CustomerName, int Customers, int Lines, decimal Amount);

/// <summary>
/// บันทึกการส่งของ (SCR-08, BR-003, BR-004). The delivery typed on a line is kept as it is typed
/// (<see cref="SetPendingAsync"/>); "บันทึก" (<see cref="SaveAsync"/>) then processes <b>every</b> line that has a quantity, in
/// every order, in one transaction: delivered in full → the backorder of the line is closed; in part → what is left is
/// ค้าง − ส่ง; a quantity of 0 → nothing is recorded. As before nothing stops a delivery of more than the backorder (the
/// backorder goes negative, ⚠ BR-003 #3) or checks the date or the invoice number; the stock is not touched (#28).
/// </summary>
public sealed class SalesDeliveryRegistry(SalesDbContext db)
{
    public const int InvoiceNoLength = 11;
    public const int LotLength = 255;

    public async Task<ServiceResult> SetPendingAsync(int lineId, byte[] lineRowVersion, PendingDeliveryInput input)
    {
        var line = await db.SalesOrderLines.FirstOrDefaultAsync(l => l.Id == lineId);
        if (line is null) return ServiceResult.Fail("ไม่พบบรรทัด ORDER นี้ อาจถูกส่งครบหรือลบไปแล้ว");
        line.ExpectRowVersion(lineRowVersion);
        var invoiceNo = Clean(input.InvoiceNo);
        var lot = Clean(input.Lot)?.ToUpperInvariant(); // LOT is converted to capitals as typed (BR-003)
        var errors = new List<string>();
        if (invoiceNo?.Length > InvoiceNoLength) errors.Add($"เลขที่บิลยาวได้ไม่เกิน {InvoiceNoLength} ตัว");
        if (lot?.Length > LotLength) errors.Add($"Lot ยาวได้ไม่เกิน {LotLength} ตัว");
        if (input.Quantity < 0 || input.Boxes < 0) errors.Add("จำนวนส่งและจำนวนกล่องต้องไม่ติดลบ");
        if (errors.Count > 0) return new ServiceResult(false, errors);

        line.PendingDeliveryDate = input.DeliveryDate;
        line.PendingInvoiceNo = invoiceNo;
        line.PendingInvoiceLine = input.InvoiceLine;
        line.PendingQuantity = input.Quantity;
        line.PendingAmount = SalesOrderRules.Amount(input.Quantity, line.UnitPrice); // DL_NET follows DL_QTY (BR-004)
        line.PendingLot = lot;
        line.PendingBoxes = input.Boxes;
        await db.SaveChangesAsync();
        return ServiceResult.Ok(line.Id);
    }

    /// <summary>The "บันทึก" button.</summary>
    public async Task<DeliverySaveResult> SaveAsync()
    {
        var orders = await db.SalesOrders.Include(o => o.Lines).Include(o => o.Customer)
            .Where(o => o.Lines.Any(l => l.PendingQuantity != null)).OrderBy(o => o.OrderNo).ToListAsync();
        int complete = 0, partial = 0, zero = 0;
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var order in orders)
        {
            foreach (var line in order.Lines.Where(l => l.PendingQuantity != null).OrderBy(l => l.LineNo).ToList())
            {
                var quantity = line.PendingQuantity!.Value;
                if (quantity == 0)
                {
                    zero++; // BR-003 #4: recorded and deleted at once — no delivery, the backorder as it was
                }
                else
                {
                    var done = line.OutstandingQuantity - quantity == 0; // MARK a: ส่งครบ
                    db.Deliveries.Add(new Delivery
                    {
                        OrderNo = order.OrderNo, OrderDate = order.OrderDate, LineNo = line.LineNo, Customer = order.Customer,
                        CustomerName = order.CustomerName, SalesTerritoryId = order.SalesTerritoryId, ProductId = line.ProductId,
                        ProductName = line.ProductName, Unit = line.Unit, UnitPrice = line.UnitPrice, DueDate = order.DeliveryDate,
                        DeliveryDate = line.PendingDeliveryDate, InvoiceNo = line.PendingInvoiceNo, InvoiceLine = line.PendingInvoiceLine,
                        Lot = line.PendingLot, Quantity = quantity, Amount = line.PendingAmount, Boxes = line.PendingBoxes, Complete = done,
                    });
                    line.OutstandingQuantity -= quantity;
                    line.OutstandingAmount = done ? null : SalesOrderRules.Amount(line.OutstandingQuantity, line.UnitPrice); // BR-003 step 4: ค้างเหลือ × ราคา; a closed line has no value
                    if (done) complete++; else partial++;
                }
                line.PendingDeliveryDate = null;
                line.PendingInvoiceNo = null;
                line.PendingInvoiceLine = null;
                line.PendingQuantity = null;
                line.PendingAmount = null;
                line.PendingLot = null;
                line.PendingBoxes = null;
            }
            // BR-003 step 6: a line delivered in full leaves the backorder; an order left with no line goes (its history of
            // deliveries stays). A line the history still holds stays as its รับ values.
            var gone = order.Lines.Where(l => l.OutstandingQuantity == 0 && l.ReceivedQuantity is null).ToList();
            foreach (var line in gone) db.SalesOrderLines.Remove(line);
            if (order.Lines.Except(gone).Any()) continue;
            db.SalesOrders.Remove(order);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new DeliverySaveResult(complete, partial, zero);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>
/// แก้ไข/ลบรายการส่งของ (SCR-09, BR-014): the rows of the history of deliveries are edited directly; the amount follows the
/// quantity and price. Deleting or changing a delivery does <b>not</b> give the backorder back to the order (⚠ Q-57 kept).
/// </summary>
public sealed class SalesDeliveryEditor(SalesDbContext db, IProductLookup? products = null)
{
    public async Task<ServiceResult> SaveAsync(int id, DeliveryEdit edit)
    {
        var delivery = await db.Deliveries.Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == id);
        if (delivery is null) return ServiceResult.Fail("ไม่พบรายการส่งนี้ อาจถูกลบไปแล้ว");
        delivery.ExpectRowVersion(edit.RowVersion);

        var errors = new List<string>();
        var orderNo = Clean(edit.OrderNo);
        var invoiceNo = Clean(edit.InvoiceNo);
        var lot = Clean(edit.Lot)?.ToUpperInvariant();
        if (orderNo is null) errors.Add("กรุณากรอกเลขที่ ORDER");
        else if (orderNo.Length > SalesOrderRegistry.OrderNoLength) errors.Add($"เลขที่ ORDER ยาวได้ไม่เกิน {SalesOrderRegistry.OrderNoLength} ตัว");
        if (invoiceNo?.Length > SalesDeliveryRegistry.InvoiceNoLength) errors.Add($"เลขที่บิลยาวได้ไม่เกิน {SalesDeliveryRegistry.InvoiceNoLength} ตัว");
        if (lot?.Length > SalesDeliveryRegistry.LotLength) errors.Add($"Lot ยาวได้ไม่เกิน {SalesDeliveryRegistry.LotLength} ตัว");
        if (edit.Quantity < 0 || edit.UnitPrice < 0 || edit.Boxes < 0) errors.Add("จำนวน ราคา และจำนวนกล่องต้องไม่ติดลบ");
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == edit.CustomerId);
        if (customer is null) errors.Add("กรุณาเลือกลูกค้าที่มีในทะเบียนลูกค้า");
        if (edit.SalesTerritoryId is { } territoryId && !await db.SalesTerritories.AnyAsync(t => t.Id == territoryId)) errors.Add("ไม่พบเขตการขายที่เลือก");
        ProductRef? product = null;
        if (edit.ProductId != delivery.ProductId)
        {
            product = products is null ? null : await products.FindAsync(edit.ProductId);
            if (product is null) errors.Add("กรุณาเลือกสินค้าที่มีในทะเบียนสินค้า");
        }
        if (errors.Count > 0) return new ServiceResult(false, errors);

        var recompute = edit.Quantity != delivery.Quantity || edit.UnitPrice != delivery.UnitPrice;
        delivery.OrderNo = orderNo!;
        delivery.OrderDate = edit.OrderDate;
        delivery.Customer = customer!;
        delivery.CustomerName = Clean(edit.CustomerName) ?? customer!.Name;
        delivery.SalesTerritoryId = edit.SalesTerritoryId;
        if (product is not null)
        {
            delivery.ProductId = product.Id;
            delivery.ProductName = Clean(edit.ProductName) ?? product.Name;
            delivery.Unit = Clean(edit.Unit) ?? product.Unit;
        }
        else
        {
            delivery.ProductName = Clean(edit.ProductName) ?? delivery.ProductName;
            delivery.Unit = Clean(edit.Unit) ?? delivery.Unit;
        }
        delivery.UnitPrice = edit.UnitPrice;
        delivery.DueDate = edit.DueDate;
        delivery.DeliveryDate = edit.DeliveryDate;
        delivery.InvoiceNo = invoiceNo;
        delivery.InvoiceLine = edit.InvoiceLine;
        delivery.Lot = lot;
        delivery.Quantity = edit.Quantity;
        delivery.Boxes = edit.Boxes;
        if (recompute) delivery.Amount = SalesOrderRules.Amount(edit.Quantity, edit.UnitPrice); // DL_NET = DL_QTY × U_PRICE (BR-004)
        await db.SaveChangesAsync();
        return ServiceResult.Ok(delivery.Id);
    }

    /// <summary>
    /// เพิ่มรายการส่ง (แก้ไข 21/12/2569): a delivery keyed from the edit screen on a backorder line, with the same effect as "บันทึก" of SCR-08 (BR-003):
    /// sent in full → the line (and an order left with no line) leaves the backorder; in part → the backorder is ค้าง − ส่ง. Lot in capitals;
    /// the value is quantity × the price of the order line (BR-004). The invoice number is required — the delivery belongs to a bill.
    /// </summary>
    public async Task<ServiceResult> AddAsync(DeliveryAdd add)
    {
        var order = await db.SalesOrders.Include(o => o.Customer).Include(o => o.Lines).FirstOrDefaultAsync(o => o.Lines.Any(l => l.Id == add.LineId));
        var line = order?.Lines.FirstOrDefault(l => l.Id == add.LineId);
        if (order is null || line is null) return ServiceResult.Fail("ไม่พบบรรทัด ORDER นี้ อาจถูกส่งครบหรือลบไปแล้ว");
        line.ExpectRowVersion(add.LineRowVersion);

        var invoiceNo = Clean(add.InvoiceNo);
        var lot = Clean(add.Lot)?.ToUpperInvariant();
        var errors = new List<string>();
        if (invoiceNo is null) errors.Add("กรุณากรอกเลขที่บิล");
        else if (invoiceNo.Length > SalesDeliveryRegistry.InvoiceNoLength) errors.Add($"เลขที่บิลยาวได้ไม่เกิน {SalesDeliveryRegistry.InvoiceNoLength} ตัว");
        if (lot?.Length > SalesDeliveryRegistry.LotLength) errors.Add($"Lot ยาวได้ไม่เกิน {SalesDeliveryRegistry.LotLength} ตัว");
        if (add.Quantity <= 0) errors.Add("จำนวนส่งต้องมากกว่า 0");
        if (add.Boxes < 0) errors.Add("จำนวนกล่องต้องไม่ติดลบ");
        if (errors.Count > 0) return new ServiceResult(false, errors);

        var done = line.OutstandingQuantity - add.Quantity == 0; // MARK a: ส่งครบ
        var delivery = new Delivery
        {
            OrderNo = order.OrderNo, OrderDate = order.OrderDate, LineNo = line.LineNo, Customer = order.Customer,
            CustomerName = order.CustomerName, SalesTerritoryId = order.SalesTerritoryId, ProductId = line.ProductId,
            ProductName = line.ProductName, Unit = line.Unit, UnitPrice = line.UnitPrice, DueDate = order.DeliveryDate,
            DeliveryDate = add.DeliveryDate, InvoiceNo = invoiceNo, InvoiceLine = add.InvoiceLine, Lot = lot, Quantity = add.Quantity,
            Amount = SalesOrderRules.Amount(add.Quantity, line.UnitPrice), Boxes = add.Boxes, Complete = done,
        };
        db.Deliveries.Add(delivery);
        line.OutstandingQuantity -= add.Quantity;
        line.OutstandingAmount = done ? null : SalesOrderRules.Amount(line.OutstandingQuantity, line.UnitPrice);
        if (done && line.ReceivedQuantity is null)
        {
            db.SalesOrderLines.Remove(line);
            if (order.Lines.All(l => l.Id == line.Id)) db.SalesOrders.Remove(order); // BR-003 step 6: an order left with no line goes, its deliveries stay
        }
        await db.SaveChangesAsync();
        return ServiceResult.Ok(delivery.Id);
    }

    /// <summary>
    /// คีย์รายการส่งของเอง (แก้ไข 25/12/2569): several deliveries keyed on one screen, each as <see cref="AddAsync"/>, all or none. The same
    /// backorder line may be on two rows (two lots of one product). An error names its row (1 = the first of <paramref name="rows"/>).
    /// </summary>
    public Task<ServiceResult> AddManyAsync(IReadOnlyList<DeliveryAdd> rows) => AddKeyedAsync(rows.Select(r => new KeyedDelivery(r)).ToList());

    /// <summary>As <see cref="AddManyAsync"/>, where a row may also be keyed whole (แก้ไข 25/12/2569, as <see cref="AddFreeAsync"/>): all or none.</summary>
    public async Task<ServiceResult> AddKeyedAsync(IReadOnlyList<KeyedDelivery> rows)
    {
        if (rows.Count == 0) return ServiceResult.Fail("ไม่มีรายการให้บันทึก");
        await using var transaction = await db.Database.BeginTransactionAsync();
        var saved = new Dictionary<int, byte[]>(); // the row version of a line this batch has already cut
        var lastId = 0;
        for (var i = 0; i < rows.Count; i++)
        {
            ServiceResult result;
            var row = rows[i].Cut;
            if (row is not null)
            {
                if (saved.TryGetValue(row.LineId, out var version)) row = row with { LineRowVersion = version };
                result = await AddAsync(row);
            }
            else result = await AddFreeAsync([rows[i].Free!]);
            // AddFreeAsync numbers its own rows: the number here is the one on this screen
            if (!result.Succeeded) return new ServiceResult(false, result.Errors.Select(e => $"แถว {i + 1}: {(row is null ? e[(e.IndexOf(": ", StringComparison.Ordinal) + 2)..] : e)}").ToList());
            lastId = result.Id!.Value;
            if (row is not null && db.SalesOrderLines.Local.FirstOrDefault(l => l.Id == row.LineId) is { } line) saved[row.LineId] = line.RowVersion;
        }
        await transaction.CommitAsync();
        return ServiceResult.Ok(lastId);
    }

    /// <summary>
    /// เพิ่มรายการส่งต่อท้ายบิล (แก้ไข 25/12/2569): records what was typed, all or none. It does not look at, or cut, any backorder and
    /// leaves the ORDER as it is. ลำดับ is the next one of the เลขที่ ORDER; วันที่ ORDER and กำหนดส่ง are copied when the ORDER is known.
    /// </summary>
    public async Task<ServiceResult> AddFreeAsync(IReadOnlyList<FreeDelivery> rows)
    {
        if (rows.Count == 0) return ServiceResult.Fail("ไม่มีรายการให้บันทึก");
        var errors = new List<string>();
        var deliveries = new List<Delivery>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var at = $"แถว {i + 1}: ";
            var before = errors.Count;
            var orderNo = Clean(row.OrderNo);
            var invoiceNo = Clean(row.InvoiceNo);
            var lot = Clean(row.Lot)?.ToUpperInvariant();
            if (orderNo is null) errors.Add(at + "กรุณากรอกเลขที่ ORDER");
            else if (orderNo.Length > SalesOrderRegistry.OrderNoLength) errors.Add(at + $"เลขที่ ORDER ยาวได้ไม่เกิน {SalesOrderRegistry.OrderNoLength} ตัว");
            if (invoiceNo is null) errors.Add(at + "กรุณากรอกเลขที่บิล");
            else if (invoiceNo.Length > SalesDeliveryRegistry.InvoiceNoLength) errors.Add(at + $"เลขที่บิลยาวได้ไม่เกิน {SalesDeliveryRegistry.InvoiceNoLength} ตัว");
            if (lot?.Length > SalesDeliveryRegistry.LotLength) errors.Add(at + $"Lot ยาวได้ไม่เกิน {SalesDeliveryRegistry.LotLength} ตัว");
            if (row.Quantity <= 0) errors.Add(at + "จำนวนส่งต้องมากกว่า 0");
            if (row.UnitPrice < 0 || row.Boxes < 0) errors.Add(at + "ราคาและจำนวนกล่องต้องไม่ติดลบ");
            var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == row.CustomerId);
            if (customer is null) errors.Add(at + "กรุณาเลือกร้านค้าที่มีในทะเบียนลูกค้า");
            var product = products is null ? null : await products.FindAsync(row.ProductId);
            if (product is null) errors.Add(at + "กรุณาเลือกสินค้าที่มีในทะเบียนสินค้า");
            if (errors.Count > before) continue;

            var order = await db.SalesOrders.AsNoTracking().Include(o => o.Lines).FirstOrDefaultAsync(o => o.OrderNo == orderNo);
            var sent = await db.Deliveries.AsNoTracking().Where(d => d.OrderNo == orderNo).ToListAsync();
            var same = sent.Where(d => d.CustomerId == customer!.Id).OrderByDescending(d => d.Id).FirstOrDefault();
            var used = sent.Select(d => d.LineNo).Concat(order?.Lines.Select(l => l.LineNo) ?? []).Concat(deliveries.Where(d => d.OrderNo == orderNo).Select(d => d.LineNo)).ToHashSet();
            var lineNo = row.LineNo is > 0 and var typed && !used.Contains(typed) ? typed : used.DefaultIfEmpty().Max() + 1; // the typed ลำดับ if it is free
            deliveries.Add(new Delivery
            {
                OrderNo = orderNo!, OrderDate = same?.OrderDate ?? order?.OrderDate, DueDate = same?.DueDate ?? order?.DeliveryDate, LineNo = lineNo,
                Customer = customer!, CustomerName = Clean(row.CustomerName) ?? customer!.Name,
                SalesTerritoryId = same?.SalesTerritoryId ?? customer!.SalesTerritoryId,
                ProductId = product!.Id, ProductName = Clean(row.ProductName) ?? product.Name, Unit = Clean(row.Unit) ?? product.Unit, UnitPrice = row.UnitPrice,
                DeliveryDate = row.DeliveryDate, InvoiceNo = invoiceNo, InvoiceLine = row.InvoiceLine, Lot = lot, Quantity = row.Quantity,
                Amount = SalesOrderRules.Amount(row.Quantity, row.UnitPrice), Boxes = row.Boxes, Complete = true,
            });
        }
        if (errors.Count > 0) return new ServiceResult(false, errors);
        db.Deliveries.AddRange(deliveries);
        await db.SaveChangesAsync();
        return ServiceResult.Ok(deliveries[^1].Id);
    }

    /// <summary>ลบรายการส่ง (the delete button with a confirmation, instead of clearing a field, BR-021). Already gone succeeds.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, byte[] rowVersion)
    {
        var delivery = await db.Deliveries.Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == id);
        if (delivery is null) return ServiceResult.Ok();
        delivery.ExpectRowVersion(rowVersion);
        db.Deliveries.Remove(delivery);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>The public, read-only face of the deliveries (ADR 0002): what SCR-08 / SCR-09 and the delivery reports read.</summary>
public sealed class SalesDeliveryDirectory(SalesDbContext db, IProductLookup? products = null)
{
    /// <summary>The order numbers that still have a backorder, for the choice on SCR-08.</summary>
    public async Task<IReadOnlyList<string>> BackorderNumbersAsync(string? text = null, int max = 100)
    {
        var term = text?.Trim();
        return await db.SalesOrders.AsNoTracking().Where(o => o.Lines.Any(l => l.OutstandingQuantity != 0))
            .Where(o => string.IsNullOrEmpty(term) || o.OrderNo.Contains(term)).OrderBy(o => o.OrderNo).Take(max).Select(o => o.OrderNo).ToListAsync();
    }

    /// <summary>The backorder lines of an order with what is typed on them, by เลขที่บิล then ลำดับ (SCR-08).</summary>
    public async Task<IReadOnlyList<DeliveryLineDto>> GetLinesAsync(string orderNo)
    {
        var number = orderNo.Trim();
        var order = await db.SalesOrders.AsNoTracking().Include(o => o.Customer).Include(o => o.Lines).FirstOrDefaultAsync(o => o.OrderNo == number);
        if (order is null) return [];
        var codes = new Dictionary<int, string?>();
        foreach (var id in order.Lines.Select(l => l.ProductId).Distinct()) codes[id] = products is null ? null : (await products.FindAsync(id))?.Code;
        return order.Lines.Where(l => l.OutstandingQuantity != 0).OrderBy(l => l.PendingInvoiceNo ?? "").ThenBy(l => l.LineNo)
            .Select(l => new DeliveryLineDto(order.Id, order.OrderNo, order.OrderDate, order.Customer.Code, order.CustomerName, order.DeliveryDate, l.Id, l.LineNo,
                l.ProductId, codes[l.ProductId], l.ProductName, l.Unit, l.UnitPrice, l.OutstandingQuantity, l.PendingDeliveryDate, l.PendingInvoiceNo,
                l.PendingInvoiceLine, l.PendingQuantity, l.PendingAmount, l.PendingLot, l.PendingBoxes, l.RowVersion)).ToList();
    }

    /// <summary>
    /// คีย์รายการส่งของเอง: why the typed เลขที่ ORDER (and ลำดับ) has no backorder line — already sent (with the bills and days it went
    /// on), a ลำดับ that is not among those still owed, or no such ORDER.
    /// </summary>
    public async Task<string> NoBackorderReasonAsync(string orderNo, int lineNo)
    {
        var number = orderNo.Trim();
        var open = await db.SalesOrderLines.Where(l => l.OutstandingQuantity != 0 && db.SalesOrders.Any(o => o.Id == l.SalesOrderId && o.OrderNo == number))
            .Select(l => l.LineNo).OrderBy(n => n).ToListAsync();
        var sent = db.Deliveries.AsNoTracking().Where(d => d.OrderNo == number);
        if (open.Count > 0) sent = sent.Where(d => d.LineNo == lineNo); // only that line: the others are still owed
        var bills = (await sent.Select(d => new { d.InvoiceNo, d.DeliveryDate }).Distinct().ToListAsync())
            .OrderBy(b => b.DeliveryDate).ThenBy(b => b.InvoiceNo)
            .Select(b => string.Join(" ", new[]
            {
                string.IsNullOrEmpty(b.InvoiceNo) ? "ไม่มีเลขที่บิล" : $"บิล {b.InvoiceNo}",
                b.DeliveryDate is { } day ? $"วันที่ {ThaiDate.Format(day)}" : "",
            }).TrimEnd())
            .ToList();
        var owed = open.Count > 0 ? $" (ลำดับที่ค้างส่ง: {string.Join(", ", open)})" : "";
        if (bills.Count == 0) return open.Count > 0 ? $"ORDER {number} ไม่มีลำดับ {lineNo} ค้างส่ง{owed}" : $"ไม่พบ ORDER {number} ที่ยังค้างส่ง";
        var what = open.Count > 0 ? $"ORDER {number} ลำดับ {lineNo}" : $"ORDER {number}";
        return $"{what} ส่งครบแล้ว — {string.Join(", ", bills)}{owed}";
    }

    /// <summary>คีย์รายการส่งของเอง: the shop of an ORDER (the order's, or of its latest delivery) to start a row keyed whole with.</summary>
    public async Task<(int CustomerId, string? CustomerName)?> OrderShopAsync(string orderNo)
    {
        var number = orderNo.Trim();
        var order = await db.SalesOrders.AsNoTracking().Where(o => o.OrderNo == number).Select(o => new { o.CustomerId, o.CustomerName }).FirstOrDefaultAsync();
        if (order is not null) return (order.CustomerId, order.CustomerName);
        var sent = await db.Deliveries.AsNoTracking().Where(d => d.OrderNo == number).OrderByDescending(d => d.Id).Select(d => new { d.CustomerId, d.CustomerName }).FirstOrDefaultAsync();
        return sent is null ? null : (sent.CustomerId, sent.CustomerName);
    }

    /// <summary>How many lines have a quantity typed — what "บันทึก" will process, in every order.</summary>
    public Task<int> CountPendingAsync() => db.SalesOrderLines.CountAsync(l => l.PendingQuantity != null);

    /// <summary>SCR-09: the deliveries of an invoice, an order or a day, by วันที่ส่ง, เลขที่บิล, ลำดับ (all given must match).</summary>
    public async Task<IReadOnlyList<DeliveryDto>> SearchAsync(DeliverySearch search, int max = 500)
    {
        var query = db.Deliveries.AsNoTracking().Include(d => d.Customer).AsQueryable();
        if (Clean(search.InvoiceNo) is { } invoice) query = query.Where(d => d.InvoiceNo == invoice);
        if (Clean(search.OrderNo) is { } order) query = query.Where(d => d.OrderNo == order);
        if (search.Date is { } date) query = query.Where(d => d.DeliveryDate == date);
        return (await query.OrderBy(d => d.DeliveryDate).ThenBy(d => d.InvoiceNo).ThenBy(d => d.OrderNo).ThenBy(d => d.LineNo).Take(max).ToListAsync())
            .Select(ToDto).ToList();
    }

    /// <summary>
    /// SCR-09 เลขที่บิล (แก้ไข 14/12/2569): the bills whose number contains what was typed so far — the ones that start with it
    /// first, then the newest number — so a part of the number is enough (as ORDER เก่า, <c>SalesOrderDirectory.SuggestByNumberAsync</c>).
    /// เลขที่บิล is text, so the 0 in front is kept: "01184" finds 0118400, not 118400.
    /// </summary>
    public async Task<IReadOnlyList<InvoiceSuggestion>> SuggestInvoicesAsync(string? text, int max = 20)
    {
        var typed = text?.Trim();
        if (string.IsNullOrEmpty(typed)) return [];
        return (await InvoicePageAsync(typed, max)).Items;
    }

    /// <summary>
    /// ช่องค้นเลขที่บิล (แก้ไข 16/12/2569): the bills whose number contains <paramref name="text"/> (those that start with it first, then the
    /// newest number) or, with no text, every bill, the latest วันที่ส่ง first; the first <paramref name="take"/> and how many there are.
    /// </summary>
    public async Task<PagedResult<InvoiceSuggestion>> InvoicePageAsync(string? text, int take)
    {
        var typed = text?.Trim();
        var source = db.Deliveries.AsNoTracking().Where(d => d.InvoiceNo != null && d.InvoiceNo != "");
        if (!string.IsNullOrEmpty(typed)) source = source.Where(d => d.InvoiceNo!.Contains(typed));
        var grouped = source.GroupBy(d => d.InvoiceNo!)
            .Select(g => new
            {
                InvoiceNo = g.Key, Date = g.Max(d => d.DeliveryDate), Customer = g.Min(d => d.Customer.Code), Customers = g.Select(d => d.CustomerId).Distinct().Count(),
                Lines = g.Count(), Amount = g.Sum(d => d.Amount ?? 0),
            });
        var total = await source.Select(d => d.InvoiceNo).Distinct().CountAsync();
        var bills = await (string.IsNullOrEmpty(typed)
                ? grouped.OrderByDescending(b => b.Date).ThenByDescending(b => b.InvoiceNo)
                : grouped.OrderBy(b => b.InvoiceNo.StartsWith(typed) ? 0 : 1).ThenByDescending(b => b.InvoiceNo))
            .Take(take).ToListAsync();
        if (bills.Count == 0) return new PagedResult<InvoiceSuggestion>([], total);
        var numbers = bills.Select(b => b.InvoiceNo).ToList();
        var names = (await db.Deliveries.AsNoTracking().Where(d => numbers.Contains(d.InvoiceNo!))
                .Select(d => new { d.InvoiceNo, d.Customer.Code, d.CustomerName }).Distinct().ToListAsync())
            .GroupBy(n => (n.InvoiceNo!, n.Code)).ToDictionary(g => g.Key, g => g.Min(n => n.CustomerName) ?? "");
        return new PagedResult<InvoiceSuggestion>(bills.Select(b => new InvoiceSuggestion(b.InvoiceNo, b.Date, b.Customer ?? "", names.GetValueOrDefault((b.InvoiceNo, b.Customer ?? ""), ""),
            b.Customers, b.Lines, b.Amount)).ToList(), total);
    }

    public async Task<DeliveryDto?> GetAsync(int id)
        => await db.Deliveries.AsNoTracking().Include(d => d.Customer).FirstOrDefaultAsync(d => d.Id == id) is { } d ? ToDto(d) : null;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static DeliveryDto ToDto(Delivery d) => new(d.Id, d.OrderNo, d.OrderDate, d.LineNo, d.CustomerId, d.Customer.Code, d.CustomerName, d.SalesTerritoryId,
        d.ProductId, d.ProductName, d.Unit, d.UnitPrice, d.DueDate, d.DeliveryDate, d.InvoiceNo, d.InvoiceLine, d.Lot, d.Quantity, d.Amount, d.Boxes, d.Complete, d.RowVersion);
}
