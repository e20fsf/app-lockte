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
    public void Starts_with_keeps_only_what_begins_with_the_text_and_shows_how_much_to_mark()
    {
        PickItem<string>[] items =
        [
            new("1", "MI0877", "ของไหว้", "ครั้ง · บิลเงินสด", null),
            new("2", "MI0754", "จ้างรถส่งของ", "คัน", null),
            new("3", "MI1517", "ค่าเดินทางของ Auditor", "บาท · บริษัท เอสจีเอส", null),
        ];
        string[] Hits(string text) => PickList.Arrange(items, text, PickSort.All, new HashSet<string>(), startsWith: true).Select(i => i.Code).ToArray();
        Assert.Equal(["MI0877"], Hits("ของ"));
        Assert.Equal(["MI0754"], Hits("mi07"));
        Assert.Equal(["MI0877"], Hits("MI0877 ของ"));
        Assert.Equal(["MI1517"], Hits("บริษัท"));
        Assert.Equal(3, Hits("").Length);
        Assert.Equal(3, PickItem<string>.HitLength("ของไหว้", " ของ "));
        Assert.Equal(0, PickItem<string>.HitLength("จ้างรถส่งของ", "ของ"));
    }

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
