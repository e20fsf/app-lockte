using System.Globalization;

namespace Lockte.Web.Monitoring;

/// <summary>CPU time from the first line of <c>/proc/stat</c>: all of it, the part spent idle (idle + iowait), and its parts.</summary>
public readonly record struct CpuTimes(ulong Total, ulong Idle, ulong User = 0, ulong System = 0, ulong IoWait = 0, ulong Steal = 0)
{
    /// <summary>Share of each part between two readings, 0–100 (user includes nice; system includes irq/softirq).</summary>
    public static CpuBreakdown? Breakdown(CpuTimes before, CpuTimes after)
    {
        if (after.Total <= before.Total) return null;
        double total = after.Total - before.Total;
        double Share(ulong a, ulong b) => b >= a ? 100.0 * (b - a) / total : 0;
        return new CpuBreakdown(Share(before.User, after.User), Share(before.System, after.System),
            Share(before.IoWait, after.IoWait), Share(before.Steal, after.Steal));
    }

    /// <summary>Busy share between two readings, 0–100; null when no time passed.</summary>
    public static double? BusyPercent(CpuTimes before, CpuTimes after)
    {
        if (after.Total <= before.Total) return null;
        var total = after.Total - before.Total;
        var idle = after.Idle >= before.Idle ? after.Idle - before.Idle : 0;
        return Math.Clamp(100.0 * (total - Math.Min(idle, total)) / total, 0, 100);
    }
}

public sealed record CpuBreakdown(double User, double System, double IoWait, double Steal);

/// <summary>Bytes read and written by the server's disks so far (<c>/proc/diskstats</c>, the whole server).</summary>
public readonly record struct DiskIo(ulong ReadBytes, ulong WrittenBytes);

/// <summary>Bytes received and sent by the network interfaces so far (<c>/proc/net/dev</c>: in the container, the app's own).</summary>
public readonly record struct NetIo(ulong ReceivedBytes, ulong SentBytes);

/// <summary>A mounted file system as <c>df</c> shows it: space and inodes.</summary>
public sealed record MountStats(string Mount, string Type, long TotalBytes, long UsedBytes, long Inodes, long InodesUsed)
{
    public double UsedPercent => TotalBytes == 0 ? 0 : 100.0 * UsedBytes / TotalBytes;
    public double InodesPercent => Inodes == 0 ? 0 : 100.0 * InodesUsed / Inodes;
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
        ulong At(int i) => i < values.Length ? values[i] : 0;
        var total = values.Take(8).Aggregate(0UL, (sum, v) => sum + v);
        return new CpuTimes(total, At(3) + At(4), At(0) + At(1), At(2) + At(5) + At(6), At(4), At(7));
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

    /// <summary>Whole disks only (sda, vda, nvme0n1, xvda…): partitions, loop, ram and device-mapper devices would count bytes twice.</summary>
    public static DiskIo? ParseDiskStats(string procDiskstats)
    {
        ulong read = 0, written = 0;
        var any = false;
        foreach (var line in procDiskstats.Split('\n'))
        {
            var f = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (f.Length < 10 || !IsWholeDisk(f[2])) continue;
            // fields: major minor name reads merged sectorsRead msRead writes merged sectorsWritten … (sector = 512 bytes)
            if (!ulong.TryParse(f[5], out var sectorsRead) || !ulong.TryParse(f[9], out var sectorsWritten)) continue;
            read += sectorsRead * 512;
            written += sectorsWritten * 512;
            any = true;
        }
        return any ? new DiskIo(read, written) : null;
    }

    private static bool IsWholeDisk(string name)
        => (name.StartsWith("sd") || name.StartsWith("vd") || name.StartsWith("xvd") || name.StartsWith("hd")) && !char.IsDigit(name[^1])
           || name.StartsWith("nvme") && !name.Contains('p');

    public static NetIo? ParseNetDev(string procNetDev)
    {
        ulong received = 0, sent = 0;
        var any = false;
        foreach (var line in procNetDev.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var name = line[..colon].Trim();
            if (name == "lo") continue;
            var f = line[(colon + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (f.Length < 9 || !ulong.TryParse(f[0], out var rx) || !ulong.TryParse(f[8], out var tx)) continue;
            received += rx;
            sent += tx;
            any = true;
        }
        return any ? new NetIo(received, sent) : null;
    }

    /// <summary>
    /// <c>df -PT</c> joined with <c>df -PTi</c> (POSIX format, sizes in 1K blocks), real file systems only, one row per device
    /// (the same disk mounted at several places — volumes, bind mounts — is shown once).
    /// </summary>
    public static IReadOnlyList<MountStats> ParseDf(string dfSpace, string dfInodes)
    {
        static IEnumerable<string[]> Rows(string text) => text.Split('\n').Skip(1)
            .Select(l => l.Split([' ', '\t', '\r'], StringSplitOptions.RemoveEmptyEntries)).Where(f => f.Length >= 7);
        var inodes = Rows(dfInodes).GroupBy(f => f[6]).ToDictionary(g => g.Key, g => g.First());
        string[] real = ["ext2", "ext3", "ext4", "xfs", "btrfs", "zfs", "overlay", "ntfs", "vfat"];
        return Rows(dfSpace)
            .Where(f => real.Contains(f[1]))
            .GroupBy(f => f[0]).Select(g => g.OrderBy(f => f[6].Length).First())
            .Select(f =>
            {
                inodes.TryGetValue(f[6], out var i);
                long L(string v) => long.TryParse(v, out var n) ? n : 0;
                return new MountStats(f[6], f[1], L(f[2]) * 1024, L(f[3]) * 1024, i is null ? 0 : L(i[2]), i is null ? 0 : L(i[3]));
            })
            .OrderBy(m => m.Mount, StringComparer.Ordinal).ToList();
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
