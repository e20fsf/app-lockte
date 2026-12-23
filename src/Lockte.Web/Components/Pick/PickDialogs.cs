using Lockte.Prod;
using Lockte.Purch;
using Lockte.Sales;
using Lockte.SharedKernel;
using Lockte.Web.Accounts;
using MudBlazor;

namespace Lockte.Web.Components.Pick;

/// <summary>
/// เปิดหน้าต่างเลือก ลูกค้า สินค้า ผู้ขาย วัตถุดิบ (แก้ไข 12/12/2569) จากปุ่มค้นหาท้ายช่องเลือกทุกหน้า: returns the item chosen, or null
/// when the window was closed. Usage = how often each is on an ORDER / ใบสั่งซื้อ.
/// </summary>
public sealed class PickDialogs(IDialogService dialogs, ScopedServices services, CurrentUser user)
{
    /// <summary>The icon at the end of a pick box that opens the window.</summary>
    public const string Icon = Icons.Material.Filled.ManageSearch;

    public Task<CustomerDto?> CustomerAsync(IReadOnlyList<CustomerDto>? candidates = null)
        => OpenAsync<CustomerDto>("customer", "เลือกลูกค้า", "พิมพ์รหัส ชื่อ เบอร์โทร หรือจังหวัด", async () =>
        {
            var list = candidates ?? await services.RunAsync<CustomerDirectory, IReadOnlyList<CustomerDto>>(d => d.GetAllAsync());
            var usage = await services.RunAsync<SalesUsage, IReadOnlyDictionary<int, Usage>>(u => u.CustomersAsync());
            return (IReadOnlyList<PickItem<CustomerDto>>)list.Select(c => new PickItem<CustomerDto>(c, c.Code, c.Name, Join(c.Phone1, c.Phone2, c.Province), usage.GetValueOrDefault(c.Id))).ToList();
        });

    /// <param name="only">Only the products this box takes (e.g. สินค้าซื้อมาขาย).</param>
    public Task<ProductListItem?> ProductAsync(Func<ProductListItem, bool>? only = null)
        => OpenAsync<ProductListItem>("product", "เลือกสินค้า", "พิมพ์รหัส หรือชื่อสินค้า", async () =>
        {
            var list = await services.RunAsync<ProductDirectory, IReadOnlyList<ProductListItem>>(d => d.SearchAsync(null, null, int.MaxValue));
            var usage = await services.RunAsync<SalesUsage, IReadOnlyDictionary<int, Usage>>(u => u.ProductsAsync());
            return (IReadOnlyList<PickItem<ProductListItem>>)list.Where(p => only?.Invoke(p) ?? true)
                .Select(p => new PickItem<ProductListItem>(p, p.Code, p.Name, p.Unit, usage.GetValueOrDefault(p.Id))).ToList();
        });

    public Task<SupplierDto?> SupplierAsync(bool productionOnly = false)
        => OpenAsync<SupplierDto>("supplier", "เลือกผู้ขาย", "พิมพ์รหัส ชื่อ เบอร์โทร หรือที่อยู่", async () =>
        {
            var list = await services.RunAsync<SupplierDirectory, IReadOnlyList<SupplierDto>>(d => d.SearchAsync(null, null, productionOnly));
            var usage = await services.RunAsync<PurchUsage, IReadOnlyDictionary<int, Usage>>(u => u.SuppliersAsync());
            return (IReadOnlyList<PickItem<SupplierDto>>)list.Select(s => new PickItem<SupplierDto>(s, s.Code, s.Name, Join(s.Tel1, s.Address1, s.Address2), usage.GetValueOrDefault(s.Id))).ToList();
        });

    public Task<MaterialDto?> MaterialAsync()
        => OpenAsync<MaterialDto>("material", "เลือกวัตถุดิบ", "พิมพ์ส่วนต้นของรหัส ชื่อ หรือผู้ขายล่าสุด", async () =>
        {
            var list = await services.RunAsync<MaterialDirectory, IReadOnlyList<MaterialDto>>(d => d.SearchAsync(null, int.MaxValue));
            var usage = await services.RunAsync<PurchUsage, IReadOnlyDictionary<int, Usage>>(u => u.MaterialsAsync());
            return (IReadOnlyList<PickItem<MaterialDto>>)list.Select(m => new PickItem<MaterialDto>(m, m.Code, m.Name, Join(m.Unit, m.LatestSupplierName), usage.GetValueOrDefault(m.Id))).ToList();
        }, () => services.RunAsync<MaterialDirectory, IReadOnlyList<string>>(d => d.GetGroupsAsync()), startsWith: true);

    /// <summary>The orders of one screen's own list (แก้ไขและลบการรับวัตถุดิบ): หมายเลขใบสั่งซื้อ and the supplier, no usage.</summary>
    public Task<ReceivableOrder?> PurchaseOrderAsync(IReadOnlyList<ReceivableOrder> candidates)
        => OpenAsync<ReceivableOrder>("purchase-order", "เลือกใบสั่งซื้อ", "พิมพ์เลขที่ใบสั่งซื้อ หรือชื่อผู้ขาย",
            () => Task.FromResult<IReadOnlyList<PickItem<ReceivableOrder>>>(candidates.Select(o => new PickItem<ReceivableOrder>(o, PurchaseOrderNo.Shown(o.OrderNo), o.SupplierName, null, null)).ToList()));

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));

    private async Task<T?> OpenAsync<T>(string kind, string title, string placeholder, Func<Task<IReadOnlyList<PickItem<T>>>> load,
        Func<Task<IReadOnlyList<string>>>? loadGroups = null, bool startsWith = false) where T : class
    {
        var parameters = new DialogParameters<PickDialog<T>>
        {
            { d => d.Title, title },
            { d => d.Placeholder, placeholder },
            { d => d.PinKey, $"{user.UserName}:{kind}" },
            { d => d.Load, load },
            { d => d.LoadGroups, loadGroups },
            { d => d.StartsWith, startsWith },
        };
        var options = new DialogOptions { CloseOnEscapeKey = true, CloseButton = true, MaxWidth = MaxWidth.Medium, FullWidth = true };
        var dialog = await dialogs.ShowAsync<PickDialog<T>>(title, parameters, options);
        var result = await dialog.Result;
        return result is { Canceled: false, Data: T chosen } ? chosen : null;
    }
}
