namespace Lockte.SharedKernel;

/// <summary>
/// The first <see cref="Items"/> of a list and how many there are in all (<see cref="Total"/>): the document finders show 50 at a
/// time with "แสดงเพิ่มอีก 50" (แก้ไข 16/12/2569).
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total)
{
    public static PagedResult<T> Empty { get; } = new([], 0);
}
