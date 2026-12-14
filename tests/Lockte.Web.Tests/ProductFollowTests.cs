using Lockte.Prod;
using Lockte.Web.Components.Pick;

namespace Lockte.Web.Tests;

/// <summary>แก้ไข 14/12/2569, no database: a new รหัสสินค้า on a line brings its ชื่อสินค้า and หน่วย (แก้ไขรายการส่งของ, ORDER).</summary>
public sealed class ProductFollowTests
{
    [Fact] // the user's case: SD090 picked over a line that still named the old product
    public void A_new_code_replaces_the_name_and_unit_of_the_old_one()
        => Assert.Equal(("ขาตั้ง SD090", "ชิ้น"),
            ProductFollow.NameAndUnit(new ProductListItem(2, "SD090", "ขาตั้ง SD090", "ชิ้น"), "NSR DB/สีฟ้า สกินแพ็ค", "คู่"));

    [Fact] // a product without a unit leaves no stale unit of the old one
    public void A_product_without_a_unit_clears_the_unit()
        => Assert.Equal(("ขาตั้ง", ""), ProductFollow.NameAndUnit(new ProductListItem(2, "SD090", "ขาตั้ง", null), "เดิม", "คู่"));

    [Fact] // clearing the code keeps what is typed
    public void No_code_keeps_the_name_and_unit()
        => Assert.Equal(("NSR DB/สีฟ้า สกินแพ็ค", "คู่"), ProductFollow.NameAndUnit(null, "NSR DB/สีฟ้า สกินแพ็ค", "คู่"));
}
