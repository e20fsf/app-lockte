using Lockte.SharedKernel;

namespace Lockte.Web.Components.Pick;

/// <summary>One row of the หน้าต่างเลือก: the item itself, what the row shows and searches, and how much it is used.</summary>
public sealed record PickItem<T>(T Value, string Code, string Name, string? Detail, Usage? Usage)
{
    public int Uses => Usage?.Count ?? 0;
    public DateOnly? Last => Usage?.Last;

    /// <summary>Every word typed must be in the รหัส, the ชื่อ or the detail (โทร ที่อยู่ หน่วย …), in any case.</summary>
    public bool Matches(IReadOnlyList<string> words)
        => words.All(w => Code.Contains(w, StringComparison.OrdinalIgnoreCase) || Name.Contains(w, StringComparison.OrdinalIgnoreCase)
                          || (Detail?.Contains(w, StringComparison.OrdinalIgnoreCase) ?? false));

    /// <summary>
    /// ค้นแบบขึ้นต้นด้วย (22/12/2569): the whole text typed must be the start of the รหัส, of the ชื่อ, of "รหัส ชื่อ", or of one part of the detail
    /// (หน่วย · ผู้ขาย) — not somewhere inside. No text = every row.
    /// </summary>
    public bool StartsWith(string? text)
    {
        var term = Normalize(text);
        if (term.Length == 0) return true;
        return Code.StartsWith(term, StringComparison.OrdinalIgnoreCase) || Normalize(Name).StartsWith(term, StringComparison.OrdinalIgnoreCase)
               || Normalize($"{Code} {Name}").StartsWith(term, StringComparison.OrdinalIgnoreCase)
               || (Detail?.Split('·').Any(part => Normalize(part).StartsWith(term, StringComparison.OrdinalIgnoreCase)) ?? false);
    }

    /// <summary>How many leading characters of <paramref name="value"/> the text typed covers (to show red and bold), 0 when it is not the start of it.</summary>
    public static int HitLength(string value, string? text)
    {
        var term = (text ?? "").Trim();
        return term.Length > 0 && value.StartsWith(term, StringComparison.OrdinalIgnoreCase) ? term.Length : 0;
    }

    private static string Normalize(string? text) => string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>The tabs of the หน้าต่างเลือก: how the list is sorted (and, for ปักหมุด, which rows it keeps).</summary>
public enum PickSort { Frequent, Recent, Pinned, All }

public static class PickList
{
    /// <summary>The rows to show for <paramref name="text"/> under <paramref name="sort"/>; ties and the ทั้งหมด tab go by รหัส. <paramref name="startsWith"/> = only what starts with the text (วัตถุดิบ).</summary>
    public static IEnumerable<PickItem<T>> Arrange<T>(IEnumerable<PickItem<T>> items, string? text, PickSort sort, IReadOnlySet<string> pinned,
        bool startsWith = false)
    {
        var words = (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var found = startsWith ? items.Where(i => i.StartsWith(text)) : items.Where(i => i.Matches(words));
        return sort switch
        {
            PickSort.Frequent => found.OrderByDescending(i => i.Uses).ThenByDescending(i => i.Last).ThenBy(i => i.Code, StringComparer.Ordinal),
            PickSort.Recent => found.OrderByDescending(i => i.Last.HasValue).ThenByDescending(i => i.Last).ThenBy(i => i.Code, StringComparer.Ordinal),
            PickSort.Pinned => found.Where(i => pinned.Contains(i.Code)).OrderBy(i => i.Code, StringComparer.Ordinal),
            _ => found.OrderBy(i => i.Code, StringComparer.Ordinal),
        };
    }
}

/// <summary>
/// หมวดของหน้าต่างเลือก (15/12/2569): a row's group is the longest of the code prefixes its รหัส starts with
/// (วัตถุดิบ: กลุ่มรหัสวัตถุดิบ), or <see cref="Other"/>. Shown as รหัสนำหน้า until the groups have names.
/// </summary>
public static class PickGroups
{
    public const string Other = "อื่น ๆ";

    public static string Of(string code, IReadOnlyList<string> prefixes)
        => prefixes.Where(p => p.Length > 0 && code.StartsWith(p, StringComparison.OrdinalIgnoreCase)).MaxBy(p => p.Length) ?? Other;

    /// <summary>The groups that have rows, by รหัสนำหน้า, with <see cref="Other"/> last.</summary>
    public static IReadOnlyList<(string Group, int Count)> Count(IEnumerable<string> groupOfEachRow)
        => groupOfEachRow.GroupBy(g => g)
            .OrderBy(g => g.Key == Other).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => (g.Key, g.Count())).ToList();
}
