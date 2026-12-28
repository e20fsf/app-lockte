using System.Diagnostics;
using System.Runtime.InteropServices;
using Lockte.Web.Accounts;
using Lockte.Web.Audit;
using Lockte.Web.Reports;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lockte.Web.Monitoring;

/// <summary>
/// Settings <c>Monitor:*</c>. In the container the app cannot see the server's own name, IP or OS (it sees the container's),
/// so install.sh puts them in <c>.env</c> and compose passes them in; the paths are the server's folders mounted read-only.
/// Blank = that part of /admin/monitor says it is not set up.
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
    /// <summary>The server's COMPOSE_PROFILES: with "nas" or "offsite" in it, /admin/monitor expects those copies.</summary>
    public string? OffsiteProfiles { get; set; }
    /// <summary>The backup container's <c>BACKUP_AT</c> ("02:00"), for "next backup".</summary>
    public string? BackupAt { get; set; }
    /// <summary>Caddy's JSON access log (the proxy's log volume, read-only).</summary>
    public string? AccessLogPath { get; set; }
    /// <summary><c>host:port</c> of the HTTPS proxy, to read its certificate (<c>proxy:443</c>).</summary>
    public string? TlsEndpoint { get; set; }
    /// <summary>The time server the clock is compared with (SNTP); blank = no check.</summary>
    public string? NtpServer { get; set; } = "time.google.com";
    /// <summary>The server's <c>/var/lib/update-notifier</c> and <c>/boot</c>, read-only: OS updates and a kernel waiting for a restart.</summary>
    public string? UpdateNotifierPath { get; set; }
    public string? BootPath { get; set; }
    /// <summary>The two folders shared with the server's OS update service (<see cref="OsUpdate"/>): requests (written here) and status (read only).</summary>
    public string? UpdateRequestPath { get; set; }
    public string? UpdateStatusPath { get; set; }
    /// <summary>How long the minute samples (graphs) and the login attempts are kept.</summary>
    public int SampleRetentionDays { get; set; } = 30;
    public int LoginRetentionDays { get; set; } = 60;
    public AlertOptions Alerts { get; set; } = new();
}

public sealed record HostInfo(string Name, string? Ip, string Os, string? Kernel, TimeSpan? Uptime, int Cores);

public sealed record Rates(double ReadPerSecond, double WritePerSecond);

public sealed record MonitorSnapshot(
    DateTimeOffset At, HostInfo Host, double? CpuPercent, double[]? Load, MemoryStats? Memory, DiskStats? Disk,
    DatabaseStats? Database, string? DatabaseError, BackupStatus Backup, string AppVersion, DateTimeOffset AppStartedAt)
{
    public CpuBreakdown? Cpu { get; init; }
    /// <summary>Bytes a second over the CPU sample: the server's disks, and the app container's network.</summary>
    public Rates? DiskIo { get; init; }
    public Rates? Network { get; init; }
    public int OnlineUsers { get; init; }
    public long AppMemoryBytes { get; init; }
}

public sealed record ServerDetails(IReadOnlyList<MountStats> Mounts, ClockCheck? Clock, HostUpdates Updates, TlsCheck? Tls, NetIo? NetworkTotal);

public sealed record RuntimeInfo(
    string Dotnet, long WorkingSet, long ManagedHeap, long GcHeapSize, int Gen0, int Gen1, int Gen2, TimeSpan GcPause, int Threads,
    int PoolThreads, long PendingWork, int Handles);

public sealed record AppDetails(RuntimeInfo Runtime, PrintStatsSnapshot Printing, IReadOnlyList<LoggedError> Errors, int ErrorsSinceStart, int WarningsSinceStart,
    DateTimeOffset ErrorsSince, AppActivity? Activity, string? ActivityError);

public sealed record SecurityDetails(SecurityStats Logins, IReadOnlyList<OnlineUser> Online, AccessSummary? Access, bool AccessConfigured, TlsCheck? Tls,
    HostUpdates Updates, bool? GoLive, OsUpdateStatus OsUpdate);

/// <summary>What /admin/monitor shows, read fresh each time (a few slow checks are cached for minutes).</summary>
public sealed class ServerMonitor(
    MonitorOptions options, string connectionString, AppVersion version, IServiceScopeFactory scopes, OnlineUsers online,
    RecentErrors errors, ReportPdfRenderer printer, ILogger<ServerMonitor> logger)
{
    private static readonly TimeSpan CpuSample = TimeSpan.FromMilliseconds(400);
    private readonly Cached<ClockCheck?> clock = new(TimeSpan.FromMinutes(15));
    private readonly Cached<TlsCheck?> tls = new(TimeSpan.FromMinutes(30));

    public MonitorOptions Options => options;

    public async Task<MonitorSnapshot> ReadAsync(CancellationToken cancel = default)
    {
        var stat1 = Proc("stat") is { } s1 ? HostStats.ParseCpu(s1) : null;
        var disk1 = Proc("diskstats") is { } d1 ? HostStats.ParseDiskStats(d1) : null;
        var net1 = Proc("net/dev") is { } n1 ? HostStats.ParseNetDev(n1) : null;
        var started = Stopwatch.GetTimestamp();
        var database = ReadDatabaseAsync(cancel);
        await Task.Delay(CpuSample, cancel);
        var stat2 = Proc("stat") is { } s2 ? HostStats.ParseCpu(s2) : null;
        var disk2 = Proc("diskstats") is { } d2 ? HostStats.ParseDiskStats(d2) : null;
        var net2 = Proc("net/dev") is { } n2 ? HostStats.ParseNetDev(n2) : null;
        var seconds = Stopwatch.GetElapsedTime(started).TotalSeconds;
        var (db, error) = await database;

        var now = DateTimeOffset.Now;
        var host = new HostInfo(
            Name: Blank(options.HostName) ?? Environment.MachineName,
            Ip: Blank(options.HostIp),
            Os: Blank(options.HostOs) ?? RuntimeInformation.OSDescription,
            Kernel: Proc("sys/kernel/osrelease")?.Trim(),
            Uptime: Proc("uptime") is { } up ? HostStats.ParseUptime(up) : TimeSpan.FromMilliseconds(Environment.TickCount64),
            Cores: Environment.ProcessorCount);

        static Rates? Rate(ulong a1, ulong a2, ulong b1, ulong b2, double seconds)
            => seconds <= 0 ? null : new((a2 >= a1 ? a2 - a1 : 0) / seconds, (b2 >= b1 ? b2 - b1 : 0) / seconds);

        return new MonitorSnapshot(
            now, host, stat1 is { } b && stat2 is { } a ? CpuTimes.BusyPercent(b, a) : null,
            Proc("loadavg") is { } load ? HostStats.ParseLoad(load) : null,
            Proc("meminfo") is { } mem ? HostStats.ParseMemory(mem) : null,
            HostStats.ReadDisk(Blank(options.DiskPath) ?? AppContext.BaseDirectory),
            db, error,
            BackupStatus.Read(options.BackupsPath, now, options.OffsiteProfiles),
            version.Text,
            new DateTimeOffset(Process.GetCurrentProcess().StartTime))
        {
            Cpu = stat1 is { } cb && stat2 is { } ca ? CpuTimes.Breakdown(cb, ca) : null,
            DiskIo = disk1 is { } x1 && disk2 is { } x2 ? Rate(x1.ReadBytes, x2.ReadBytes, x1.WrittenBytes, x2.WrittenBytes, seconds) : null,
            Network = net1 is { } y1 && net2 is { } y2 ? Rate(y1.ReceivedBytes, y2.ReceivedBytes, y1.SentBytes, y2.SentBytes, seconds) : null,
            OnlineUsers = online.Count,
            AppMemoryBytes = Environment.WorkingSet,
        };
    }

    public async Task<ServerDetails> ReadServerAsync(CancellationToken cancel = default)
    {
        var space = await HostChecks.RunAsync("df", "-PT", cancel);
        var inodes = await HostChecks.RunAsync("df", "-PTi", cancel);
        var mounts = space is null || inodes is null ? [] : HostStats.ParseDf(space, inodes);
        return new(mounts, await ClockAsync(cancel), Updates(), await TlsAsync(cancel),
            Proc("net/dev") is { } n ? HostStats.ParseNetDev(n) : null);
    }

    public Task<ClockCheck?> ClockAsync(CancellationToken cancel = default)
        => Blank(options.NtpServer) is { } server ? clock.GetAsync(() => HostChecks.ClockAsync(server, cancel)!) : Task.FromResult<ClockCheck?>(null);

    public Task<TlsCheck?> TlsAsync(CancellationToken cancel = default)
        => Blank(options.TlsEndpoint) is { } endpoint ? tls.GetAsync(() => HostChecks.TlsAsync(endpoint, cancel)!) : Task.FromResult<TlsCheck?>(null);

    public HostUpdates Updates() => HostChecks.Updates(options.UpdateNotifierPath, options.BootPath, Proc("sys/kernel/osrelease"));

    public async Task<SecurityDetails> ReadSecurityAsync(CancellationToken cancel = default)
    {
        var now = DateTimeOffset.UtcNow;
        await using var scope = scopes.CreateAsyncScope();
        var logins = await SecurityStats.ReadAsync(scope.ServiceProvider.GetRequiredService<MonitorDbContext>(),
            scope.ServiceProvider.GetRequiredService<AccountsDbContext>(), now, TimeSpan.FromHours(24), cancel);
        AccessSummary? access = null;
        try { access = await AccessLog.ReadAsync(options.AccessLogPath, TimeSpan.FromHours(24), now, cancel); }
        catch (IOException e) { logger.LogWarning(e, "Monitor: access log"); }
        bool? goLive = null;
        try
        {
            await using var c = new NpgsqlConnection(connectionString);
            await c.OpenAsync(cancel);
            await using var cmd = new NpgsqlCommand("select shobj_description(oid, 'pg_database') from pg_database where datname = current_database()", c);
            goLive = await cmd.ExecuteScalarAsync(cancel) as string == DatabaseDetails.GoLiveComment;
        }
        catch (NpgsqlException e) { logger.LogWarning(e, "Monitor: go-live flag"); }
        return new(logins, await online.ListAsync(), access, Blank(options.AccessLogPath) is not null, await TlsAsync(cancel), Updates(), goLive, OsUpdateNow());
    }

    public OsUpdateStatus OsUpdateNow() => OsUpdate.Read(options.UpdateRequestPath, options.UpdateStatusPath, DateTimeOffset.UtcNow);

    public bool RequestOsUpdate(string admin)
    {
        var done = OsUpdate.Request(options.UpdateRequestPath, options.UpdateStatusPath, admin);
        logger.LogWarning("Monitor: {Admin} asked for an OS update ({Result})", admin, done ? "requested" : "not accepted");
        return done;
    }

    public async Task<DatabaseDetails> ReadDatabaseDetailsAsync(CancellationToken cancel = default)
    {
        await using var c = new NpgsqlConnection(connectionString);
        await c.OpenAsync(cancel);
        return await DatabaseDetails.ReadAsync(c, cancel);
    }

    public async Task<bool> CancelQueryAsync(int pid, string admin)
    {
        await using var c = new NpgsqlConnection(connectionString);
        await c.OpenAsync();
        var done = await DatabaseDetails.CancelAsync(c, pid);
        logger.LogWarning("Monitor: {Admin} cancelled database query pid {Pid} ({Result})", admin, pid, done ? "cancelled" : "not running");
        return done;
    }

    public async Task<AccountResult> UnlockAsync(string userId, string admin)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().OverrideUserName = admin;
        return await scope.ServiceProvider.GetRequiredService<UserAdminService>().UnlockAsync(userId);
    }

    public async Task<AppDetails> ReadAppAsync(CancellationToken cancel = default)
    {
        AppActivity? activity = null;
        string? activityError = null;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            activity = await AppActivity.ReadAsync(scope.ServiceProvider.GetRequiredService<AuditDbContext>(), DateTimeOffset.Now, cancel);
        }
        catch (Exception e) when (e is NpgsqlException or InvalidOperationException) { activityError = e.Message; }
        return new(Runtime(), printer.Stats, errors.Newest(50), errors.TotalErrors, errors.TotalWarnings, errors.Since, activity, activityError);
    }

    public static RuntimeInfo Runtime()
    {
        using var process = Process.GetCurrentProcess();
        var gc = GC.GetGCMemoryInfo();
        return new(RuntimeInformation.FrameworkDescription, process.WorkingSet64, GC.GetTotalMemory(false), gc.HeapSizeBytes,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetTotalPauseDuration(), process.Threads.Count,
            ThreadPool.ThreadCount, ThreadPool.PendingWorkItemCount, process.HandleCount);
    }

    public async Task<IReadOnlyList<MonitorSample>> SamplesAsync(TimeSpan range, CancellationToken cancel = default)
    {
        var since = DateTimeOffset.UtcNow - range;
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MonitorDbContext>().Samples.AsNoTracking()
            .Where(s => s.At >= since).OrderBy(s => s.At).ToListAsync(cancel);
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
    internal static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>A slow check kept for a while (the time server, the certificate).</summary>
    private sealed class Cached<T>(TimeSpan keep)
    {
        private (DateTimeOffset At, T Value)? last;
        private readonly SemaphoreSlim gate = new(1, 1);

        public async Task<T> GetAsync(Func<Task<T>> read)
        {
            if (last is { } l && DateTimeOffset.UtcNow - l.At < keep) return l.Value;
            await gate.WaitAsync();
            try
            {
                if (last is { } again && DateTimeOffset.UtcNow - again.At < keep) return again.Value;
                var value = await read();
                last = (DateTimeOffset.UtcNow, value);
                return value;
            }
            finally { gate.Release(); }
        }
    }
}

public static class MonitorRegistration
{
    public static IServiceCollection AddServerMonitor(this IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        var options = configuration.GetSection("Monitor").Get<MonitorOptions>() ?? new MonitorOptions();
        services.AddSingleton(options);
        services.AddSingleton<OnlineUsers>();
        services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler, OnlineUsersCircuitHandler>();
        services.AddHttpContextAccessor();
        services.AddSingleton<RecentErrors>();
        services.AddSingleton<ILoggerProvider, RecentErrorsLoggerProvider>();
        services.AddSingleton(sp => new ServerMonitor(options, connectionString, sp.GetRequiredService<AppVersion>(),
            sp.GetRequiredService<IServiceScopeFactory>(), sp.GetRequiredService<OnlineUsers>(), sp.GetRequiredService<RecentErrors>(),
            sp.GetRequiredService<ReportPdfRenderer>(), sp.GetRequiredService<ILogger<ServerMonitor>>()));
        services.AddHttpClient();
        services.AddSingleton<AlertSender>();
        services.AddSingleton<MonitorAlerts>();
        services.AddHostedService<MonitorSampler>();
        return services;
    }
}
