using Lockte.SharedKernel.Persistence;
using Lockte.Web.Accounts;
using Lockte.Web.Audit;
using Lockte.Web.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Lockte.Web.Tests;

/// <summary>The /admin/monitor readers that parse what Linux, Caddy and the backup job write.</summary>
public class MonitorParserTests
{
    [Fact]
    public void Cpu_breakdown_splits_user_system_iowait_and_steal()
    {
        // user nice system idle iowait irq softirq steal
        var before = HostStats.ParseCpu("cpu  100 0 50 800 50 0 0 0 0 0\n")!.Value;
        var after = HostStats.ParseCpu("cpu  160 0 70 880 90 0 0 10 0 0\n")!.Value;

        var b = CpuTimes.Breakdown(before, after)!;
        Assert.Equal(28.57, b.User, 2);   // 60 of 210
        Assert.Equal(9.52, b.System, 2);  // 20
        Assert.Equal(19.05, b.IoWait, 2); // 40
        Assert.Equal(4.76, b.Steal, 2);   // 10
    }

    [Fact]
    public void Disk_io_counts_whole_disks_only()
    {
        var io = HostStats.ParseDiskStats("""
               8       0 sda 100 0 2000 50 300 0 4000 70 0 0 0
               8       1 sda1 90 0 1900 40 290 0 3900 60 0 0 0
               7       0 loop0 5 0 100 1 0 0 0 0 0 0 0
             259       0 nvme0n1 10 0 1000 5 20 0 3000 5 0 0 0
             259       1 nvme0n1p1 10 0 1000 5 20 0 3000 5 0 0 0
            """)!.Value;

        Assert.Equal((2000UL + 1000) * 512, io.ReadBytes);
        Assert.Equal((4000UL + 3000) * 512, io.WrittenBytes);
        Assert.Null(HostStats.ParseDiskStats("   7 0 loop0 5 0 100 1 0 0 0 0 0 0 0"));
    }

    [Fact]
    public void Network_leaves_out_loopback()
    {
        var net = HostStats.ParseNetDev("""
            Inter-|   Receive                                                |  Transmit
             face |bytes    packets errs drop fifo frame compressed multicast|bytes    packets errs drop fifo colls carrier compressed
                lo:  999999     100    0    0    0     0          0         0   999999     100    0    0    0     0       0          0
              eth0: 1500000    2000    0    0    0     0          0         0   300000    1000    0    0    0     0       0          0
            """)!.Value;

        Assert.Equal(1500000UL, net.ReceivedBytes);
        Assert.Equal(300000UL, net.SentBytes);
    }

    [Fact]
    public void Df_keeps_real_file_systems_once_per_device_with_inodes()
    {
        var mounts = HostStats.ParseDf("""
            Filesystem     Type     1024-blocks      Used Available Capacity Mounted on
            overlay        overlay    127000000  12000000 109000000      10% /
            tmpfs          tmpfs          65536         0     65536       0% /dev
            /dev/sda2      ext4       127000000  12000000 109000000      10% /keys
            /dev/sda2      ext4       127000000  12000000 109000000      10% /backups
            /dev/sda1      vfat          523248      6220    517028       2% /host/boot/efi
            """, """
            Filesystem     Type      Inodes  IUsed   IFree IUse% Mounted on
            overlay        overlay  8000000 400000 7600000    5% /
            /dev/sda2      ext4     8000000 400000 7600000    5% /keys
            /dev/sda2      ext4     8000000 400000 7600000    5% /backups
            /dev/sda1      vfat           0      0       0     - /host/boot/efi
            """);

        Assert.Equal(["/", "/host/boot/efi", "/keys"], mounts.Select(m => m.Mount));
        var keys = mounts.Single(m => m.Mount == "/keys");
        Assert.Equal("ext4", keys.Type);
        Assert.Equal(127000000L * 1024, keys.TotalBytes);
        Assert.Equal(400000, keys.InodesUsed);
        Assert.Equal(5, keys.InodesPercent, 1);
    }

    [Fact]
    public void Os_updates_and_a_kernel_waiting_for_a_restart()
    {
        Assert.Equal((7, 3), HostChecks.ParseUpdatesAvailable("""

            7 updates can be applied immediately.
            3 of these updates are standard security updates.
            To see these additional updates run: apt list --upgradable
            """));
        Assert.Equal((0, 0), HostChecks.ParseUpdatesAvailable("0 updates can be applied immediately.\n"));
        Assert.Equal(((int?)null, (int?)null), HostChecks.ParseUpdatesAvailable(""));

        Assert.Equal("6.8.0-100-generic", HostChecks.NewestKernel(["vmlinuz-6.8.0-45-generic", "vmlinuz-6.8.0-100-generic", "vmlinuz-6.8.0-9-generic"]));
        Assert.True(new HostUpdates(0, 0, "6.8.0-45-generic", "6.8.0-100-generic").RebootForKernel);
        Assert.False(new HostUpdates(0, 0, "6.8.0-100-generic", "6.8.0-100-generic").RebootForKernel);
        Assert.Null(new HostUpdates(null, null, "6.8.0-45-generic", null).RebootForKernel);
    }

    [Fact]
    public void Access_log_counts_the_window_by_status_client_and_failing_path()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        string Line(double secondsAgo, string ip, string uri, int status)
            => $$"""{"level":"info","ts":{{(now.ToUnixTimeMilliseconds() / 1000.0 - secondsAgo).ToString(System.Globalization.CultureInfo.InvariantCulture)}},"logger":"http.log.access","request":{"remote_ip":"172.18.0.1","client_ip":"{{ip}}","method":"GET","uri":"{{uri}}"},"status":{{status}}}""";

        var summary = AccessLog.Summarize([
            Line(90_000, "1.1.1.1", "/old", 200),           // before the 24 h window
            "not json",
            Line(600, "203.0.113.9", "/.env", 404),
            Line(500, "203.0.113.9", "/wp-login.php?x=1", 404),
            Line(400, "203.0.113.9", "/.env", 404),
            Line(300, "10.0.0.5", "/programs", 200),
            Line(200, "10.0.0.5", "/Account/Login", 302),
            Line(100, "10.0.0.5", "/reports/x", 500),
        ], TimeSpan.FromHours(24), now);

        Assert.Equal(6, summary.Requests);
        Assert.Equal((1, 1, 3, 1), (summary.Status2xx, summary.Status3xx, summary.Status4xx, summary.Status5xx));
        Assert.Equal(new AccessCount("10.0.0.5", 3, 1), summary.TopClients[0]);
        Assert.Equal(new AccessCount("203.0.113.9", 3, 3), summary.TopClients[1]);
        Assert.Equal(new AccessCount("404 /.env", 2, 2), summary.TopErrorPaths[0]);
        Assert.Contains(summary.TopErrorPaths, p => p.Key == "404 /wp-login.php");
    }

    [Fact]
    public void Next_backup_is_today_or_tomorrow_at_backup_at()
    {
        var morning = new DateTimeOffset(2026, 12, 16, 1, 0, 0, TimeSpan.FromHours(7));
        Assert.Equal(new DateTimeOffset(2026, 12, 16, 2, 0, 0, TimeSpan.FromHours(7)), BackupStatus.NextRun("02:00", morning));
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 2, 0, 0, TimeSpan.FromHours(7)), BackupStatus.NextRun("02:00", morning.AddHours(5)));
        Assert.Null(BackupStatus.NextRun("", morning));
        Assert.Null(BackupStatus.NextRun("2am", morning));
    }

    [Fact]
    public void Backup_status_files_written_by_backup_sh_are_read()
    {
        var folder = Directory.CreateTempSubdirectory("lockte-backups-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "status"));
            File.WriteAllText(Path.Combine(folder, "status", "last-run.json"),
                """{"at":"2026-12-16T02:00:05+07:00","ok":false,"kind":"nightly","error":"pg_dump: connection refused","seconds":1}""");
            File.WriteAllText(Path.Combine(folder, "status", "restore-test.json"),
                """{"at":"2026-12-13T02:01:00+07:00","ok":true,"file":"lockte-20261213-020000.dump","tables":88,"rows":524767,"seconds":40,"error":"","mismatches":""}""");

            var status = BackupStatus.Read(folder, DateTimeOffset.Now);

            Assert.Equal(BackupState.Missing, status.State);
            Assert.False(status.LastRun!.Ok);
            Assert.Equal("pg_dump: connection refused", status.LastRun.Error);
            Assert.Equal(new DateTimeOffset(2026, 12, 16, 2, 0, 5, TimeSpan.FromHours(7)), status.LastRun.At);
            Assert.True(status.LastRestoreTest!.Ok);
            Assert.Equal(88, status.LastRestoreTest.Tables);
            Assert.Equal(524767, status.LastRestoreTest.Rows);
            Assert.Null(status.LastRestoreTest.Error);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void Copies_off_the_server_are_problems_only_when_their_profile_is_on()
    {
        var folder = Directory.CreateTempSubdirectory("lockte-backups-").FullName;
        try
        {
            var now = new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.FromHours(7));
            Directory.CreateDirectory(Path.Combine(folder, "status", "nas"));
            // offsite.sh writes the offset without a colon; Backup-LockteVm.ps1 with one
            File.WriteAllText(Path.Combine(folder, "status", "nas", "offsite.json"),
                """{"at":"2026-12-27T02:10:00+0700","ok":true,"file":"lockte-20261227-020000.dump","error":""}""");

            var off = BackupStatus.Read(folder, now, "tunnel");
            Assert.All(off.Copies, c => Assert.Equal(CopyState.NotSetUp, c.State(now)));

            var on = BackupStatus.Read(folder, now, "tunnel,nas");
            Assert.Equal([CopyState.Ok, CopyState.NoResult, CopyState.NotSetUp], on.Copies.Select(c => c.State(now)));
            Assert.Equal(CopyState.Stale, on.Copies[0].State(now.AddDays(2)));

            File.WriteAllText(Path.Combine(folder, "status", "nas", "vm.json"),
                """{"at":"2026-12-27T03:30:00+07:00","ok":false,"file":"","error":"robocopy failed (exit 8)"}""");
            var failed = BackupStatus.Read(folder, now, "tunnel,nas").Copies[1];
            Assert.Equal(CopyState.Failed, failed.State(now));
            Assert.Equal("robocopy failed (exit 8)", failed.Error);
            Assert.Equal(CopyState.Stale, (failed with { Ok = true }).State(now.AddDays(9)));

            var host = new HostInfo("lockte-webapp", null, "Ubuntu", null, null, 4);
            var snapshot = new MonitorSnapshot(now, host, 1, null, null, null, null, "x", BackupStatus.Read(folder, now, "nas,offsite"), "v", now);
            var problems = MonitorAlerts.Problems(new AlertOptions(), snapshot, 1, 0, null, now);
            Assert.Equal(["copy-drive", "copy-vm"], problems.Keys.Where(k => k.StartsWith("copy-")).Order());
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void Recent_errors_keep_the_newest_and_count_everything()
    {
        var errors = new RecentErrors();
        for (var i = 0; i < RecentErrors.Capacity + 5; i++)
            errors.Add(new LoggedError(DateTimeOffset.UtcNow, LogLevel.Error, "Lockte.Web.X", $"error {i}", null));
        errors.Add(new LoggedError(DateTimeOffset.UtcNow, LogLevel.Warning, "Lockte.Web.X", "careful", null));

        Assert.Equal(RecentErrors.Capacity + 5, errors.TotalErrors);
        Assert.Equal(1, errors.TotalWarnings);
        Assert.Equal("careful", errors.Newest(1)[0].Message);
        Assert.Equal(RecentErrors.Capacity, errors.Newest(1000).Count);
    }

    [Fact]
    public void Alert_rules_turn_a_snapshot_into_problems()
    {
        var o = new AlertOptions();
        var now = DateTimeOffset.Now;
        var host = new HostInfo("lockte-webapp", null, "Ubuntu", null, null, 4);
        var stale = new BackupStatus(BackupState.Stale, "/backups", new BackupFile("a.dump", 1, now.AddDays(-2)), 1, 1)
        {
            LastRestoreTest = new RestoreTest(now.AddDays(-9), true, "a.dump", 1, 1, 1, null, null),
        };
        var bad = new MonitorSnapshot(now, host, 99, null, new MemoryStats(100, 5, 0, 0), new DiskStats("/", 100, 10), null, "refused", stale, "v", now);

        var problems = MonitorAlerts.Problems(o, bad, cpuTenMinutes: 95, failedLoginsLastHour: 25, new ClockCheck("ntp", TimeSpan.FromSeconds(-8), null), now);

        Assert.Equal(["backup", "clock", "cpu", "database", "disk", "logins", "memory", "restore-test"], problems.Keys.Order());

        var fine = bad with
        {
            Memory = new MemoryStats(100, 60, 0, 0), Disk = new DiskStats("/", 100, 60), DatabaseError = null,
            Database = new DatabaseStats("lockte", "17.6", 1, 1, 100, now, []),
            Backup = new BackupStatus(BackupState.Ok, "/backups", new BackupFile("a.dump", 1, now.AddHours(-3)), 1, 1),
        };
        Assert.Empty(MonitorAlerts.Problems(o, fine, 10, 0, new ClockCheck("ntp", TimeSpan.FromMilliseconds(20), null), now));
    }
}

[Collection(LocalDbCollection.Name)]
public sealed class MonitorDataTests(LocalDbFixture db)
{
    [Fact]
    public async Task Logins_are_recorded_with_ip_and_summed_by_ip_and_user()
    {
        var userName = Users.NewName();
        await using (var admin = db.Scope(AppUser.AdminUserName))
            await admin.Get<UserAdminService>().CreateAsync(userName, "สมชาย", "temp1234");
        await using (var self = db.Scope(userName))
        {
            var accounts = self.Get<AccountService>();
            await accounts.CheckLoginAsync(userName, "wrong password", "198.51.100.7");
            await accounts.CheckLoginAsync(userName, "wrong password", "198.51.100.7");
            await accounts.CheckLoginAsync(userName, "temp1234", "10.0.0.9");
        }

        await using var scope = db.Scope();
        var stats = await SecurityStats.ReadAsync(scope.Get<MonitorDbContext>(), scope.Get<AccountsDbContext>(), DateTimeOffset.UtcNow, TimeSpan.FromHours(1));

        var mine = await scope.Get<MonitorDbContext>().LoginAttempts.Where(a => a.UserName == userName).OrderBy(a => a.Id).ToListAsync();
        Assert.Equal([false, false, true], mine.Select(a => a.Succeeded));
        Assert.Equal("198.51.100.7", mine[0].Ip);
        Assert.Equal(new AttemptCount(userName, 2, 1, mine[2].At), stats.ByUser.Single(u => u.Key == userName) with { Last = mine[2].At });
        Assert.Contains(stats.ByIp, i => i.Key == "198.51.100.7" && i.Failed >= 2);
        Assert.Contains(stats.TemporaryPasswords, u => u.UserName == userName);
    }

    [Fact]
    public async Task Admin_can_unlock_a_locked_account()
    {
        var userName = Users.NewName();
        await using var admin = db.Scope(AppUser.AdminUserName);
        var service = admin.Get<UserAdminService>();
        await service.CreateAsync(userName, "สมชาย", "temp1234");
        var accounts = admin.Get<AccountsDbContext>();
        var user = await accounts.Users.SingleAsync(u => u.UserName == userName);
        user.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15);
        user.AccessFailedCount = 5;
        await accounts.SaveChangesAsync();

        var locked = await SecurityStats.ReadAsync(admin.Get<MonitorDbContext>(), accounts, DateTimeOffset.UtcNow, TimeSpan.FromHours(1));
        Assert.Contains(locked.Locked, u => u.UserName == userName && u.FailedCount == 5);

        Assert.True((await service.UnlockAsync(user.Id)).Succeeded);

        await using var check = db.Scope();
        var after = await check.Get<AccountsDbContext>().Users.AsNoTracking().SingleAsync(u => u.UserName == userName);
        Assert.Null(after.LockoutEnd);
        Assert.Equal(0, after.AccessFailedCount);
    }

    [Fact]
    public async Task History_older_than_the_retention_is_deleted_and_newer_is_kept()
    {
        var key = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;
        await using var scope = db.Scope();
        var audit = scope.Get<AuditDbContext>();
        audit.History.AddRange(
            new HistoryRecord { At = now.AddDays(-61), UserName = "test", Kind = HistoryKind.Change, Table = "retention", RowKey = key, Action = HistoryActions.Added },
            new HistoryRecord { At = now.AddDays(-59), UserName = "test", Kind = HistoryKind.Change, Table = "retention", RowKey = key, Action = HistoryActions.Added });
        await audit.SaveChangesAsync();

        var keepForEver = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [HistoryRetention.Setting] = "0" }).Build();
        Assert.Equal(0, await HistoryRetention.PruneAsync(audit, keepForEver, now));
        Assert.Equal(2, await audit.History.CountAsync(h => h.RowKey == key));

        var deleted = await HistoryRetention.PruneAsync(audit, new ConfigurationBuilder().Build(), now); // default 60 days
        Assert.True(deleted >= 1);
        var left = await audit.History.AsNoTracking().Where(h => h.RowKey == key).ToListAsync();
        Assert.Single(left);
        Assert.True(left[0].At > now.AddDays(-60));
    }

    [Fact]
    public async Task Database_details_read_the_test_database()
    {
        await using var scope = db.Scope();
        var database = scope.Get<AccountsDbContext>().Database;
        await database.OpenConnectionAsync();
        var connection = (NpgsqlConnection)database.GetDbConnection();

        var details = await DatabaseDetails.ReadAsync(connection);

        Assert.Contains(details.Schemas, s => s.Schema == "auth" && s.Tables > 0);
        Assert.Contains(details.Schemas, s => s.Schema == "monitor");
        Assert.Contains(details.Connections, c => c.Count > 0);
        Assert.True(details.CacheHitPercent is null or > 0);
        Assert.True(details.SlowStatements is not null || details.SlowStatementsNote is not null);
        Assert.False(await DatabaseDetails.CancelAsync(connection, 999_999));
    }
}
