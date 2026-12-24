namespace Lockte.Web.Components;

/// <summary>What the line screens check before they save.</summary>
internal static class LineChecks
{
    /// <summary>
    /// The message for the lines that have something typed but no item chosen, or null when there is none. Such a line
    /// cannot be saved, and leaving it out in silence would lose it. Line numbers count from 1 as they stand on screen.
    /// </summary>
    public static string? WithoutItem(IEnumerable<(bool HasItem, bool HasContent)> lines, string item, string otherwise = "ลบบรรทัด")
    {
        var numbers = lines.Select((line, i) => (line, no: i + 1)).Where(x => !x.line.HasItem && x.line.HasContent).Select(x => x.no).ToList();
        return numbers.Count == 0 ? null : $"บรรทัดที่ {string.Join(", ", numbers)}: ยังไม่ได้เลือก{item} — เลือกก่อนบันทึก หรือ{otherwise}";
    }
}
