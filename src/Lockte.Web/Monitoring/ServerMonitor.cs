using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Lockte.Web.Monitoring;

/// <summary>
/// Settings <c>Monitor:*</c>. In the container the app cannot see the server's own name, IP or OS (it sees the container's),
/// so install.sh puts them in <c>.env</c> and compose passes them in.
/// </summary>
public sealed class MonitorOptions
{
    public string? HostName { get; set; }
    public string? HostIp { get; set; }
    public string? HostOs { get; set; }
    /// <summary>A folder on the disk to report (in the container: the keys volume, on the server's main disk).</summary>
    public string? DiskPath { get; set; }
    /// <summary>Where the nightly dumps are (in the container: <c>/backups</c>, read-only).</summary>
    public string? BackupsPath { get; set; }
}

public sealed record HostInfo(string Name, string? Ip, string Os, string? Kernel, TimeSpan? Uptime, int Cores);

public sealed record MonitorSnapshot(
    DateTimeOffset At, HostInfo Host, double? CpuPercent, double[]? Load, MemoryStats? Memory, DiskStats? Disk,
    DatabaseStats? Database, string? DatabaseError, BackupStatus Backup, string AppVersion, DateTimeOffset AppStartedAt);

/// <summary>What <c>/admin/monitor</c> shows: the server (CPU, RAM, disk), the database and the backups, read fresh each time.</summary>
public sealed class ServerMonitor(MonitorOptions options, string connectionString, AppVersion version, ILogger<ServerMonitor> logger)
{
    private static readonly TimeSpan CpuSample = TimeSpan.FromMilliseconds(400);

    public async Task<MonitorSnapshot> ReadAsync(CancellationToken cancel = default)
    {
        var cpuBefore = Proc("stat") is { } s1 ? HostStats.ParseCpu(s1) : null;
        var database = ReadDatabaseAsync(cancel);
        await Task.Delay(CpuSample, cancel);
        var cpuAfter = Proc("stat") is { } s2 ? HostStats.ParseCpu(s2) : null;
        var cpu = cpuBefore is { } b && cpuAfter is { } a ? CpuTimes.BusyPercent(b, a) : null;
        var (db, error) = await database;

        var now = DateTimeOffset.Now;
        var host = new HostInfo(
            Name: Blank(options.HostName) ?? Environment.MachineName,
            Ip: Blank(options.HostIp),
            Os: Blank(options.HostOs) ?? RuntimeInformation.OSDescription,
            Kernel: Proc("sys/kernel/osrelease")?.Trim(),
            Uptime: Proc("uptime") is { } up ? HostStats.ParseUptime(up) : TimeSpan.FromMilliseconds(Environment.TickCount64),
            Cores: Environment.ProcessorCount);

        return new MonitorSnapshot(
            now, host, cpu,
            Proc("loadavg") is { } load ? HostStats.ParseLoad(load) : null,
            Proc("meminfo") is { } mem ? HostStats.ParseMemory(mem) : null,
            HostStats.ReadDisk(Blank(options.DiskPath) ?? AppContext.BaseDirectory),
            db, error,
            BackupStatus.Read(options.BackupsPath, now),
            version.Text,
            new DateTimeOffset(Process.GetCurrentProcess().StartTime));
    }

    private async Task<(DatabaseStats?, string?)> ReadDatabaseAsync(CancellationToken cancel)
    {
        try { return (await DatabaseStats.ReadAsync(connectionString, cancel), null); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogWarning(e, "Monitor: database stats failed");
            return (null, e.Message);
        }
    }

    private static string? Proc(string name) => OperatingSystem.IsLinux() ? HostStats.ReadProc(name) : null;
    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public static class MonitorRegistration
{
    public static IServiceCollection AddServerMonitor(this IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        var options = configuration.GetSection("Monitor").Get<MonitorOptions>() ?? new MonitorOptions();
        services.AddSingleton(sp => new ServerMonitor(options, connectionString, sp.GetRequiredService<AppVersion>(), sp.GetRequiredService<ILogger<ServerMonitor>>()));
        return services;
    }
}
