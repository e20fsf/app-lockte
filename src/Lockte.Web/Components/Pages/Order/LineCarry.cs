namespace Lockte.Web.Components.Pages.Order;

/// <summary>
/// What a line of บันทึกผลผลิต repeats from the line above: สินค้า (with its ชื่อ and หน่วย), กะ, ชม., the material lots, แม่พิมพ์ and พนักงาน.
/// Not จำนวนดี / เสีย or ล๊อตการผลิต, which differ line by line. เครื่อง goes with it through <see cref="MachineCarry"/>.
/// </summary>
internal interface ICarryLine : IMachineLine
{
    /// <summary>A สินค้า is chosen: the line can be a source to copy from.</summary>
    bool HasProduct { get; }

    /// <summary>Nothing of what is carried has been keyed on this line yet, so filling it overwrites nothing.</summary>
    bool IsBlank { get; }

    /// <summary>The line's values came from the line above and are still waiting for the user (shown tinted).</summary>
    bool Carried { get; set; }

    /// <summary>Copies the carried values of <paramref name="source"/> onto this line.</summary>
    void CopyFrom(ICarryLine source);
}

/// <summary>
/// กรอกซ้ำได้เร็วขึ้น (ขอโดยผู้ใช้ 14/12/2569) on บันทึกผลผลิต, every แผนก:
/// <list type="bullet">
/// <item>แบบ A — starting on a blank line (focus enters any of its cells) fills it from the nearest line above that has a สินค้า; a line the user
/// already keyed is never overwritten, and the empty lines at the bottom stay empty until the user goes there.</item>
/// <item>แบบ B — "คัดลอกบรรทัดบน" (the button on the line, or Ctrl+D) copies those values again, over whatever the line holds.</item>
/// </list>
/// </summary>
internal static class LineCarry
{
    /// <summary>แบบ A: the user starts on <paramref name="line"/>; returns true when anything was filled.</summary>
    public static bool Start<T>(IReadOnlyList<T> lines, T line) where T : class, ICarryLine
    {
        var machine = MachineCarry.Start(lines, line);
        if (!line.IsBlank || Source(lines, line) is not { } source) return machine;
        line.CopyFrom(source);
        line.Carried = true;
        return true;
    }

    /// <summary>แบบ B: copies the line above onto <paramref name="line"/>, its เครื่อง too; returns false when no line above has a สินค้า.</summary>
    public static bool CopyAbove<T>(IReadOnlyList<T> lines, T line) where T : class, ICarryLine
    {
        if (Source(lines, line) is not { } source) return false;
        MachineCarry.Choose(line, source.MachineId);
        line.CopyFrom(source);
        line.Carried = true;
        return true;
    }

    private static T? Source<T>(IReadOnlyList<T> lines, T line) where T : class, ICarryLine
    {
        var index = -1;
        for (var i = 0; i < lines.Count; i++)
        {
            if (ReferenceEquals(lines[i], line)) { index = i; break; }
        }
        for (var i = index - 1; i >= 0; i--)
        {
            if (lines[i].HasProduct) return lines[i];
        }
        return null;
    }
}
