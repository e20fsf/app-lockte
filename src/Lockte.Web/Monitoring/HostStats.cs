using System.Globalization;

namespace Lockte.Web.Monitoring;

/// <summary>CPU time from the first line of <c>/proc/stat</c>: all of it, and the part spent idle (idle + iowait).</summary>
public readonly record struct CpuTimes(ulong Total, ulong Idle)
{
    /// <summary>Busy share between two readings, 0–100; null when no time passed.</summary>
    public static double? BusyPercent(CpuTimes before, CpuTimes after)
    {
        if (after.Total <= before.Total) return null;
        var total = after.Total - before.Total;
        var idle = after.Idle >= before.Idle ? after.Idle - before.Idle : 0;
        return Math.Clamp(100.0 * (total - Math.Min(idle, total)) / total, 0, 100);
    }
}

public sealed record MemoryStats(long TotalBytes, long AvailableBytes, long SwapTotalBytes, long SwapFreeBytes)
{
    public long UsedBytes => TotalBytes - AvailableBytes;
    public double UsedPercent => TotalBytes == 0 ? 0 : 100.0 * UsedBytes / TotalBytes;
    public long SwapUsedBytes => SwapTotalBytes - SwapFreeBytes;
}

public sealed record DiskStats(string Path, long TotalBytes, long FreeBytes)
{
    public long UsedBytes => TotalBytes - FreeBytes;
    public double UsedPercent => TotalBytes == 0 ? 0 : 100.0 * UsedBytes / TotalBytes;
}

/// <summary>
/// Readers of Linux <c>/proc</c>. Inside the container these files describe the whole server (no memory or CPU limit is set),
/// so the page shows the server, not only the app. The parsers are separate so they can be tested on any OS.
/// </summary>
public static class HostStats
{
    public static CpuTimes? ParseCpu(string procStat)
    {
        var line = procStat.Split('\n').FirstOrDefault(l => l.StartsWith("cpu ", StringComparison.Ordinal));
        if (line is null) return null;
        var values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1)
            .Select(v => ulong.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0).ToArray();
        if (values.Length < 4) return null;
        // user nice system idle iowait irq softirq steal [guest guest_nice — already inside user/nice]
        var total = values.Take(8).Aggregate(0UL, (sum, v) => sum + v);
        var idle = values[3] + (values.Length > 4 ? values[4] : 0);
        return new CpuTimes(total, idle);
    }

    public static MemoryStats? ParseMemory(string procMeminfo)
    {
        var kb = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var line in procMeminfo.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var number = line[(colon + 1)..].Trim().Split(' ')[0];
            if (long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var value)) kb[line[..colon]] = value;
        }
        if (!kb.TryGetValue("MemTotal", out var total)) return null;
        var available = kb.TryGetValue("MemAvailable", out var a) ? a : kb.GetValueOrDefault("MemFree");
        return new MemoryStats(total * 1024, available * 1024, kb.GetValueOrDefault("SwapTotal") * 1024, kb.GetValueOrDefault("SwapFree") * 1024);
    }

    /// <summary>The 1, 5 and 15 minute load averages.</summary>
    public static double[]? ParseLoad(string procLoadavg)
    {
        var parts = procLoadavg.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3) return null;
        var load = new double[3];
        for (var i = 0; i < 3; i++)
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out load[i])) return null;
        return load;
    }

    public static TimeSpan? ParseUptime(string procUptime)
    {
        var first = procUptime.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? TimeSpan.FromSeconds(seconds) : null;
    }

    public static string? ReadProc(string name)
    {
        try { return File.ReadAllText(Path.Combine("/proc", name)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Size of the file system that holds <paramref name="path"/> (a volume on the server's main disk in the container).</summary>
    public static DiskStats? ReadDisk(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            // DriveInfo needs a mount point / drive root: take the deepest one that contains the path.
            var drive = DriveInfo.GetDrives()
                .Where(d => d.IsReady && full.StartsWith(d.RootDirectory.FullName, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                .MaxBy(d => d.RootDirectory.FullName.Length);
            return drive is null ? null : new DiskStats(full, drive.TotalSize, drive.AvailableFreeSpace);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}
