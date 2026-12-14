using Lockte.Prod;

namespace Lockte.Web.Components.Pick;

/// <summary>
/// What follows a รหัสสินค้า picked on a line (ORDER ใหม่/แก้ไข ORDER, แก้ไขรายการส่งของ — แก้ไข 14/12/2569): the ชื่อสินค้า and
/// หน่วย of the new code replace the old ones; the ราคา is not taken from the product (BR-002) and stays as typed.
/// No code (cleared) changes nothing.
/// </summary>
public static class ProductFollow
{
    public static (string Name, string Unit) NameAndUnit(ProductListItem? product, string name, string? unit)
        => product is null ? (name, unit ?? "") : (product.Name, product.Unit ?? "");
}
