namespace Lockte.Web.Components.Pages.Order;

/// <summary>A line of บันทึกผลผลิต whose เครื่อง can be carried from the line above.</summary>
internal interface IMachineLine
{
    int? MachineId { get; set; }

    /// <summary>True once the เครื่อง of this line is settled: the user picked (or cleared) it, or it was carried from the line above.
    /// A line that only holds the department's default เครื่อง (T01, A01, P01) is not settled yet.</summary>
    bool MachineSettled { get; set; }
}

/// <summary>
/// เครื่องจำค่าจากบรรทัดก่อน (ขอโดยช่างฮวด 14/12/2569): when the user starts on a line (focus enters any of its cells),
/// a line whose เครื่อง is not settled takes the เครื่อง of the nearest line above that has one. It is filled only then, so the
/// empty lines at the bottom of the table stay as they were; a เครื่อง the user picked, or one already carried, is never overwritten.
/// </summary>
internal static class MachineCarry
{
    /// <summary>The user picked (or cleared) the เครื่อง of <paramref name="line"/>.</summary>
    public static void Choose(IMachineLine line, int? machineId)
    {
        line.MachineId = machineId;
        line.MachineSettled = true;
    }

    /// <summary>The user starts on <paramref name="line"/> (in table order <paramref name="lines"/>); returns true when its เครื่อง was filled.</summary>
    public static bool Start<T>(IReadOnlyList<T> lines, T line) where T : class, IMachineLine
    {
        if (line.MachineSettled) return false;
        var index = -1;
        for (var i = 0; i < lines.Count; i++)
        {
            if (ReferenceEquals(lines[i], line)) { index = i; break; }
        }
        for (var i = index - 1; i >= 0; i--)
        {
            if (lines[i].MachineId is not { } machineId) continue;
            line.MachineId = machineId;
            line.MachineSettled = true;
            return true;
        }
        return false;
    }
}
