using Lockte.Web.Audit;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Monitoring;

/// <summary>
/// Every minute: one <see cref="MonitorSample"/> (the graphs) and the alert rules. Once a day after 03:00 (the nightly backup is
/// at 02:00, so what goes is still in that dump): deletes samples, login attempts and change history older than they are kept.
/// </summary>
public sealed class MonitorSampler(
    ServerMonitor monitor, MonitorAlerts alerts, IServiceScopeFactory scopes, IConfiguration configuration, ILogger<MonitorSampler> logger)
    : BackgroundService
{
    public const int HousekeepingHour = 3;
    private DateOnly lastHousekeeping;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Monitor:Sampling", true)) return;
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } // let the app start first
        catch (OperationCanceledException) { return; }
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception e) { logger.LogError(e, "Monitor sampler failed"); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task TickAsync(CancellationToken cancel)
    {
        var snapshot = await monitor.ReadAsync(cancel);
        var now = DateTimeOffset.UtcNow;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MonitorDbContext>();
        db.Samples.Add(new MonitorSample
        {
            At = now, CpuPercent = snapshot.CpuPercent, MemoryPercent = snapshot.Memory?.UsedPercent, DiskPercent = snapshot.Disk?.UsedPercent,
            Load1 = snapshot.Load?[0], DatabaseBytes = snapshot.Database?.SizeBytes, Connections = snapshot.Database?.Connections,
            OnlineUsers = snapshot.OnlineUsers, AppMemoryBytes = snapshot.AppMemoryBytes,
        });
        await db.SaveChangesAsync(cancel);

        var tenMinutes = now.AddMinutes(-10);
        var cpu = await db.Samples.Where(s => s.At >= tenMinutes && s.CpuPercent != null).AverageAsync(s => s.CpuPercent, cancel);
        var hour = now.AddHours(-1);
        var failed = await db.LoginAttempts.CountAsync(a => a.At >= hour && !a.Succeeded, cancel);
        var problems = MonitorAlerts.Problems(alerts.Settings, snapshot, cpu, failed, await monitor.ClockAsync(cancel), now);
        await alerts.UpdateAsync(problems, snapshot.Host.Name, now, cancel);

        var today = DateOnly.FromDateTime(DateTime.Now);
        if (DateTime.Now.Hour >= HousekeepingHour && lastHousekeeping != today)
        {
            lastHousekeeping = today;
            await HousekeepingAsync(scope.ServiceProvider, now, cancel);
        }
    }

    private async Task HousekeepingAsync(IServiceProvider services, DateTimeOffset now, CancellationToken cancel)
    {
        var options = monitor.Options;
        var db = services.GetRequiredService<MonitorDbContext>();
        var samplesBefore = now.AddDays(-Math.Max(1, options.SampleRetentionDays));
        var samples = await db.Samples.Where(s => s.At < samplesBefore).ExecuteDeleteAsync(cancel);
        var loginsBefore = now.AddDays(-Math.Max(1, options.LoginRetentionDays));
        var logins = await db.LoginAttempts.Where(a => a.At < loginsBefore).ExecuteDeleteAsync(cancel);
        var history = await HistoryRetention.PruneAsync(services.GetRequiredService<AuditDbContext>(), configuration, now, cancel);
        logger.LogInformation("Monitor housekeeping: deleted {Samples} samples, {Logins} login attempts, {History} history rows", samples, logins, history);
    }
}
