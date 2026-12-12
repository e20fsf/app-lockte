using Lockte.SharedKernel;
using Lockte.Web.Components.Pick;

namespace Lockte.Web.Tests;

/// <summary>หน้าต่างเลือก ลูกค้า สินค้า ผู้ขาย วัตถุดิบ (แก้ไข 12/12/2569): what each tab shows, and in which order.</summary>
public sealed class PickListTests
{
    private static readonly PickItem<string>[] Items =
    [
        new("a", "01-001", "ร้านเอ", "081-111 · ชลบุรี", new Usage(3, new DateOnly(2026, 1, 5))),
        new("b", "01-002", "ร้านบี", null, new Usage(9, new DateOnly(2025, 6, 1))),
        new("c", "02-001", "ร้านซี", "ระยอง", null),
        new("d", "02-002", "บริษัทดี", null, new Usage(3, new DateOnly(2026, 12, 1))),
    ];

    private static string[] Codes(string? text, PickSort sort, params string[] pinned)
        => PickList.Arrange(Items, text, sort, pinned.ToHashSet()).Select(i => i.Code).ToArray();

    [Fact]
    public void Used_often_goes_by_count_then_latest_then_code()
        => Assert.Equal(["01-002", "02-002", "01-001", "02-001"], Codes(null, PickSort.Frequent));

    [Fact]
    public void Latest_goes_by_the_last_date_and_never_used_last()
        => Assert.Equal(["02-002", "01-001", "01-002", "02-001"], Codes(null, PickSort.Recent));

    [Fact]
    public void Pinned_keeps_only_the_pinned_by_code_and_all_is_by_code()
    {
        Assert.Equal(["01-002", "02-001"], Codes(null, PickSort.Pinned, "02-001", "01-002"));
        Assert.Equal(["01-001", "01-002", "02-001", "02-002"], Codes(null, PickSort.All));
    }

    [Fact]
    public void Every_word_typed_must_be_in_the_code_the_name_or_the_detail()
    {
        Assert.Equal(["01-001", "01-002"], Codes("01-", PickSort.All));
        Assert.Equal(["01-001"], Codes("ร้าน ชลบุรี", PickSort.All));
        Assert.Equal(["02-001"], Codes("ระยอง", PickSort.Frequent));
        Assert.Empty(Codes("ไม่มี", PickSort.All));
    }
}
