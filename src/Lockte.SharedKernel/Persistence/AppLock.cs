using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Lockte.SharedKernel.Persistence;

/// <summary>
/// A named lock held until the current transaction ends — what <c>sp_getapplock … @LockOwner = 'Transaction'</c> was on
/// SQL Server: a PostgreSQL transaction-level advisory lock on the 64-bit hash of the name. Never throws when busy, so the
/// transaction stays usable: <see cref="TryTakeAsync"/> answers false instead.
/// </summary>
public static class AppLock
{
    /// <summary>The SQL that takes the lock of the parameter <c>@name</c> and waits for it (for tests that hold a lock from another connection).</summary>
    public const string TakeSql = "SELECT pg_advisory_xact_lock(hashtextextended(@name, 0))";

    /// <summary>
    /// Takes the lock <paramref name="name"/> for the open transaction; false when someone else still holds it after
    /// <paramref name="timeout"/> (zero: no waiting).
    /// </summary>
    public static async Task<bool> TryTakeAsync(this DatabaseFacade database, string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
    {
        if (database.CurrentTransaction is null) throw new InvalidOperationException($"The lock '{name}' needs an open transaction.");
        var until = DateTime.UtcNow + timeout;
        while (true)
        {
            var granted = (await database.SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock(hashtextextended({name}, 0)) AS \"Value\"")
                .ToListAsync(cancellationToken)).Single();
            if (granted) return true;
            if (DateTime.UtcNow >= until) return false;
            await Task.Delay(100, cancellationToken);
        }
    }
}
