namespace Lockte.SharedKernel;

/// <summary>
/// หน้าต่างเลือก (ลูกค้า สินค้า ผู้ขาย วัตถุดิบ — แก้ไข 12/12/2569): how much one item is used — <see cref="Count"/> documents in the last
/// <see cref="Days"/> days (ใช้บ่อย) and the date of the latest one ever (ล่าสุด).
/// </summary>
public sealed record Usage(int Count, DateOnly? Last)
{
    /// <summary>The window ใช้บ่อย counts over.</summary>
    public const int Days = 365;

    public static DateOnly Since(DateOnly today) => today.AddDays(-Days);
}
