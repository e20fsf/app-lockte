using Lockte.SharedKernel.Persistence;
using Lockte.Web.Accounts;
using Lockte.Web.Audit;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Monitoring;

public sealed record AttemptCount(string Key, int Failed, int Succeeded, DateTimeOffset Last);
public sealed record LockedUser(string Id, string UserName, string DisplayName, DateTimeOffset LockedUntil, int FailedCount);
public sealed record TempPasswordUser(string UserName, string DisplayName, DateTimeOffset? Since);

/// <summary>Logins of the last <see cref="Window"/> and the accounts that need the admin: locked, or still on a temporary password.</summary>
public sealed record SecurityStats(
    TimeSpan Window, int Failed, int Succeeded, IReadOnlyList<AttemptCount> ByIp, IReadOnlyList<AttemptCount> ByUser,
    IReadOnlyList<LoginAttempt> Recent, IReadOnlyList<LockedUser> Locked, IReadOnlyList<TempPasswordUser> TemporaryPasswords)
{
    public static async Task<SecurityStats> ReadAsync(MonitorDbContext monitor, AccountsDbContext accounts, DateTimeOffset now, TimeSpan window, CancellationToken cancel = default)
    {
        var since = now - window;
        var attempts = await monitor.LoginAttempts.AsNoTracking().Where(a => a.At >= since).OrderByDescending(a => a.At).ToListAsync(cancel);
        static List<AttemptCount> Group(IEnumerable<LoginAttempt> rows, Func<LoginAttempt, string> key) => rows
            .GroupBy(key).Select(g => new AttemptCount(g.Key, g.Count(a => !a.Succeeded), g.Count(a => a.Succeeded), g.Max(a => a.At)))
            .OrderByDescending(c => c.Failed).ThenByDescending(c => c.Succeeded).ThenBy(c => c.Key, StringComparer.Ordinal).Take(10).ToList();

        var users = await accounts.Users.AsNoTracking().Where(u => u.IsActive).ToListAsync(cancel);
        var locked = users.Where(u => u.LockoutEnd > now)
            .Select(u => new LockedUser(u.Id, u.UserName!, u.DisplayName, u.LockoutEnd!.Value, u.AccessFailedCount))
            .OrderBy(u => u.UserName, StringComparer.OrdinalIgnoreCase).ToList();
        var temporary = users.Where(u => u.MustChangePassword)
            .Select(u => new TempPasswordUser(u.UserName!, u.DisplayName, u.UpdatedAt))
            .OrderBy(u => u.UserName, StringComparer.OrdinalIgnoreCase).ToList();

        return new(window, attempts.Count(a => !a.Succeeded), attempts.Count(a => a.Succeeded),
            Group(attempts, a => a.Ip ?? "(ไม่ทราบ)"), Group(attempts, a => a.UserName), attempts.Take(30).ToList(), locked, temporary);
    }
}

public sealed record TableActivity(string Table, int Changes, int Users, DateTimeOffset Last);

/// <summary>What people did in the app today, from the change history (audit.History): saves per table, and the newest change of each table.</summary>
public sealed record AppActivity(int ChangesToday, int UsersToday, int LoginsToday, IReadOnlyList<TableActivity> Today, IReadOnlyList<TableActivity> Latest)
{
    public static async Task<AppActivity> ReadAsync(AuditDbContext audit, DateTimeOffset now, CancellationToken cancel = default)
    {
        var local = now.ToLocalTime();
        var midnight = new DateTimeOffset(local.Date, local.Offset);
        var changes = audit.History.AsNoTracking().Where(h => h.Kind == HistoryKind.Change && h.Table != null);
        var today = await changes.Where(h => h.At >= midnight)
            .GroupBy(h => h.Table!)
            .Select(g => new { Table = g.Key, Saves = g.Select(h => h.ChangeSet).Distinct().Count(), Users = g.Select(h => h.UserName).Distinct().Count(), Last = g.Max(h => h.At) })
            .ToListAsync(cancel);
        var usersToday = await changes.Where(h => h.At >= midnight).Select(h => h.UserName).Distinct().CountAsync(cancel);
        var logins = await audit.History.AsNoTracking().CountAsync(h => h.Kind == HistoryKind.Login && h.At >= midnight && h.Action == HistoryService.LoginSucceeded, cancel);
        var latest = await changes.GroupBy(h => h.Table!)
            .Select(g => new { Table = g.Key, Last = g.Max(h => h.At) })
            .OrderByDescending(x => x.Last).Take(15).ToListAsync(cancel);
        return new(today.Sum(t => t.Saves), usersToday, logins,
            today.Select(t => new TableActivity(t.Table, t.Saves, t.Users, t.Last)).OrderByDescending(t => t.Changes).ToList(),
            latest.Select(t => new TableActivity(t.Table, 0, 0, t.Last)).ToList());
    }
}
