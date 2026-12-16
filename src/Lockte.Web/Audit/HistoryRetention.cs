using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Audit;

/// <summary>
/// ประวัติการแก้ไข (audit.History: changes, jobs, logins) is kept <c>Audit:RetentionDays</c> days (60, the user's choice on
/// 16/12/2569); older rows are deleted once a day by <see cref="Monitoring.MonitorSampler"/>. 0 or less = kept for ever.
/// The nightly dumps (kept 30 days) still have what was deleted for a while.
/// </summary>
public static class HistoryRetention
{
    public const string Setting = "Audit:RetentionDays";
    public const int DefaultDays = 60;

    public static int Days(IConfiguration configuration) => configuration.GetValue(Setting, DefaultDays);

    public static async Task<int> PruneAsync(AuditDbContext db, IConfiguration configuration, DateTimeOffset now, CancellationToken cancel = default)
    {
        var days = Days(configuration);
        if (days <= 0) return 0;
        var before = now.AddDays(-days);
        return await db.History.Where(h => h.At < before).ExecuteDeleteAsync(cancel);
    }
}
