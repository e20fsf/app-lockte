using Lockte.Web.Components;

namespace Lockte.Web.Tests;

public sealed class LineChecksTests
{
    [Fact]
    public void Lines_with_something_typed_but_no_item_are_named()
        => Assert.Equal("บรรทัดที่ 2, 4: ยังไม่ได้เลือกรหัสสินค้า — เลือกก่อนบันทึก หรือลบบรรทัด",
            LineChecks.WithoutItem([(true, true), (false, true), (false, false), (false, true)], "รหัสสินค้า"));

    [Fact]
    public void Blank_lines_and_lines_with_an_item_pass()
        => Assert.Null(LineChecks.WithoutItem([(true, false), (false, false), (true, true)], "รหัสสินค้า"));
}
