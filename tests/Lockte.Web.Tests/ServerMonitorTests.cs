using Lockte.Web.Accounts;
using Lockte.Web.Monitoring;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lockte.Web.Tests;

public class HostStatsTests
{
    [Fact]
    public void Cpu_busy_share_between_two_readings_counts_iowait_as_idle()
    {
        // user nice system idle iowait irq softirq steal guest guest_nice
        var before = HostStats.ParseCpu("cpu  100 0 50 800 50 0 0 0 0 0\ncpu0 1 2 3 4\n")!.Value;
        var after = HostStats.ParseCpu("cpu  160 0 70 880 90 0 0 0 0 0\n")!.Value;

        Assert.Equal(1000UL, before.Total);
        Assert.Equal(850UL, before.Idle);
        Assert.Equal(40.0, CpuTimes.BusyPercent(before, after)!.Value, 3); // 80 busy of 200
        Assert.Null(CpuTimes.BusyPercent(after, after));
    }

    [Fact]
    public void Memory_uses_available_not_free()
    {
        var mem = HostStats.ParseMemory("""
            MemTotal:        7602176 kB
            MemFree:          512000 kB
            MemAvailable:    6291456 kB
            SwapTotal:       2232316 kB
            SwapFree:        2232316 kB
            """)!;

        Assert.Equal(7602176L * 1024, mem.TotalBytes);
        Assert.Equal((7602176L - 6291456) * 1024, mem.UsedBytes);
        Assert.Equal(0, mem.SwapUsedBytes);
        Assert.InRange(mem.UsedPercent, 17.2, 17.3);
    }

    [Fact]
    public void Load_and_uptime()
    {
        Assert.Equal([0.15, 0.3, 1.05], HostStats.ParseLoad("0.15 0.30 1.05 1/345 12345\n")!);
        Assert.Equal(TimeSpan.FromSeconds(93784.5), HostStats.ParseUptime("93784.50 180000.00\n"));
        Assert.Null(HostStats.ParseLoad(""));
        Assert.Null(HostStats.ParseMemory("nothing here"));
    }

    [Fact]
    public void Disk_of_a_folder_is_its_drive()
    {
        var disk = HostStats.ReadDisk(AppContext.BaseDirectory)!;
        Assert.True(disk.TotalBytes > 0);
        Assert.InRange(disk.FreeBytes, 0, disk.TotalBytes);
    }
}

public class BackupStatusTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("lockte-backups-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void Latest_dump_decides_whether_backups_are_late()
    {
        var now = new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.FromHours(7));
        Write("lockte-20261214-0200.dump", 100, now.AddDays(-2));
        Write("lockte-20261216-0200.dump", 300, now.AddHours(-7));
        Write("notes.txt", 5, now);

        var ok = BackupStatus.Read(folder, now);
        Assert.Equal(BackupState.Ok, ok.State);
        Assert.Equal("lockte-20261216-0200.dump", ok.Latest!.Name);
        Assert.Equal(2, ok.Count);
        Assert.Equal(400, ok.TotalBytes);

        Assert.Equal(BackupState.Stale, BackupStatus.Read(folder, now.AddHours(20)).State); // 27 h after the last one
    }

    [Fact]
    public void No_folder_or_no_dumps()
    {
        Assert.Equal(BackupState.NotConfigured, BackupStatus.Read(null, DateTimeOffset.Now).State);
        Assert.Equal(BackupState.Missing, BackupStatus.Read(Path.Combine(folder, "nope"), DateTimeOffset.Now).State);
        Assert.Equal(BackupState.Missing, BackupStatus.Read(folder, DateTimeOffset.Now).State);
    }

    private void Write(string name, int size, DateTimeOffset at)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, new byte[size]);
        File.SetLastWriteTimeUtc(path, at.UtcDateTime);
    }
}

public class DatabaseStatsTests(LocalDbFixture db) : IClassFixture<LocalDbFixture>
{
    [Fact]
    public async Task Reads_the_database_it_is_connected_to()
    {
        await using var scope = db.Scope();
        var database = scope.Get<AccountsDbContext>().Database;
        await database.OpenConnectionAsync();

        var stats = await DatabaseStats.ReadAsync((NpgsqlConnection)database.GetDbConnection());

        Assert.StartsWith("lockte_tests_", stats.Name);
        Assert.StartsWith("17", stats.Version);
        Assert.True(stats.SizeBytes > 0);
        Assert.InRange(stats.Connections, 1, stats.MaxConnections);
        Assert.True(stats.StartedAt < DateTimeOffset.Now);
        Assert.InRange(stats.LargestTables.Count, 1, 10);
        Assert.All(stats.LargestTables, t => Assert.NotEqual("pg_catalog", t.Schema));
    }
}
