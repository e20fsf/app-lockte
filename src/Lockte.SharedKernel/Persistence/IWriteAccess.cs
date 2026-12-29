using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lockte.SharedKernel.Persistence;

/// <summary>Whether the user acting may only look (สิทธิ์ "อ่านอย่างเดียว" set per user by the admin).</summary>
public interface IWriteAccess
{
    bool ReadOnly { get; }
}

/// <summary>A DbContext a read-only user still writes through: it holds no business data.</summary>
public interface IAlwaysWritable;

/// <summary>
/// The guard of a read-only user: their database sessions are read-only, so PostgreSQL itself refuses every insert, update and
/// delete — SaveChanges, ExecuteUpdate and raw SQL alike — whatever a screen forgot to switch off. The pool resets a session
/// before it is reused, so the setting never reaches the next user.
/// </summary>
public sealed class ReadOnlySessionInterceptor(IWriteAccess access) : DbConnectionInterceptor
{
    private const string Sql = "SET default_transaction_read_only = on";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (!access.ReadOnly) return;
        using var command = connection.CreateCommand();
        command.CommandText = Sql;
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (!access.ReadOnly) return;
        await using var command = connection.CreateCommand();
        command.CommandText = Sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
