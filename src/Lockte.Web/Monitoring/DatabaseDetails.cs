using Npgsql;

namespace Lockte.Web.Monitoring;

public sealed record SchemaSize(string Schema, long SizeBytes, int Tables);
public sealed record ConnectionState(string State, int Count);
public sealed record RunningQuery(int Pid, string? User, string? Client, string State, TimeSpan Running, string? WaitingOn, string Query, int[] BlockedBy);
public sealed record VacuumInfo(string Schema, string Table, long LiveRows, long DeadRows, DateTimeOffset? LastVacuum, DateTimeOffset? LastAnalyze)
{
    public double DeadPercent => LiveRows + DeadRows == 0 ? 0 : 100.0 * DeadRows / (LiveRows + DeadRows);
}
public sealed record SlowStatement(long Calls, TimeSpan Total, TimeSpan Mean, long Rows, string Query);
public sealed record CheckpointInfo(long Timed, long Requested, TimeSpan WriteTime, long BuffersWritten, DateTimeOffset? Since);

/// <summary>The database in depth for the ฐานข้อมูล tab: one connection, read-only queries on PostgreSQL's statistics views.</summary>
public sealed record DatabaseDetails(
    IReadOnlyList<SchemaSize> Schemas, IReadOnlyList<ConnectionState> Connections, TimeSpan? LongestIdleInTransaction,
    IReadOnlyList<RunningQuery> Running, double? CacheHitPercent, long Deadlocks, long Commits, long Rollbacks, long TempBytes,
    DateTimeOffset? StatsSince, IReadOnlyList<VacuumInfo> MostDeadRows, IReadOnlyList<SlowStatement>? SlowStatements, string? SlowStatementsNote,
    int? WalFiles, long? WalBytes, CheckpointInfo? Checkpoints, bool GoLive)
{
    /// <summary>A query running longer than this is "long" on the page.</summary>
    public static readonly TimeSpan LongQuery = TimeSpan.FromSeconds(30);

    public const string GoLiveComment = "Lockte.GoLive";

    public static async Task<DatabaseDetails> ReadAsync(NpgsqlConnection c, CancellationToken cancel = default)
    {
        var schemas = await ListAsync(c, """
            select n.nspname, sum(pg_total_relation_size(t.oid))::bigint, count(*)::int
            from pg_class t join pg_namespace n on n.oid = t.relnamespace
            where t.relkind = 'r' and n.nspname not in ('pg_catalog', 'information_schema') and n.nspname not like 'pg_toast%'
            group by 1 order by 2 desc, 1
            """, r => new SchemaSize(r.GetString(0), r.GetInt64(1), r.GetInt32(2)), cancel);

        var states = await ListAsync(c, """
            select coalesce(state, 'background'), count(*)::int from pg_stat_activity
            where datname = current_database() group by 1 order by 2 desc
            """, r => new ConnectionState(r.GetString(0), r.GetInt32(1)), cancel);

        var idleTx = await ValueAsync<TimeSpan>(c, """
            select max(now() - xact_start) from pg_stat_activity
            where datname = current_database() and state like 'idle in transaction%'
            """, cancel);

        var running = await ListAsync(c, """
            select pid, usename, client_addr::text, coalesce(state, ''), now() - coalesce(query_start, backend_start),
                   wait_event_type || ':' || wait_event, left(query, 600), pg_blocking_pids(pid)
            from pg_stat_activity
            where datname = current_database() and pid <> pg_backend_pid() and state is not null and state <> 'idle'
            order by query_start nulls last
            """, r => new RunningQuery(r.GetInt32(0), Str(r, 1), Str(r, 2), r.GetString(3), r.GetFieldValue<TimeSpan>(4), Str(r, 5), r.GetString(6),
                r.GetFieldValue<int[]>(7)), cancel);

        double? hit = null;
        long deadlocks = 0, commits = 0, rollbacks = 0, temp = 0;
        DateTimeOffset? since = null;
        await using (var cmd = new NpgsqlCommand("""
            select blks_hit, blks_read, deadlocks, xact_commit, xact_rollback, temp_bytes, stats_reset
            from pg_stat_database where datname = current_database()
            """, c))
        await using (var r = await cmd.ExecuteReaderAsync(cancel))
            if (await r.ReadAsync(cancel))
            {
                var hits = r.GetInt64(0);
                var reads = r.GetInt64(1);
                hit = hits + reads == 0 ? null : 100.0 * hits / (hits + reads);
                (deadlocks, commits, rollbacks, temp) = (r.GetInt64(2), r.GetInt64(3), r.GetInt64(4), r.GetInt64(5));
                since = r.IsDBNull(6) ? null : r.GetFieldValue<DateTimeOffset>(6);
            }
        since ??= await ValueAsync<DateTimeOffset>(c, "select pg_postmaster_start_time()", cancel);

        var vacuum = await ListAsync(c, """
            select schemaname, relname, n_live_tup, n_dead_tup,
                   greatest(last_vacuum, last_autovacuum), greatest(last_analyze, last_autoanalyze)
            from pg_stat_user_tables order by n_dead_tup desc, schemaname, relname limit 10
            """, r => new VacuumInfo(r.GetString(0), r.GetString(1), r.GetInt64(2), r.GetInt64(3),
                r.IsDBNull(4) ? null : r.GetFieldValue<DateTimeOffset>(4), r.IsDBNull(5) ? null : r.GetFieldValue<DateTimeOffset>(5)), cancel);

        IReadOnlyList<SlowStatement>? slow = null;
        string? slowNote = null;
        if (await ValueAsync<bool>(c, "select exists(select 1 from pg_extension where extname = 'pg_stat_statements')", cancel) != true)
            slowNote = "ยังไม่ได้เปิด pg_stat_statements (install.sh เปิดให้บนเซิร์ฟเวอร์)";
        else
            try
            {
                slow = await ListAsync(c, """
                    select calls, total_exec_time, mean_exec_time, rows, left(query, 600) from pg_stat_statements
                    where dbid = (select oid from pg_database where datname = current_database())
                    order by total_exec_time desc limit 10
                    """, r => new SlowStatement(r.GetInt64(0), TimeSpan.FromMilliseconds(r.GetDouble(1)), TimeSpan.FromMilliseconds(r.GetDouble(2)),
                        r.GetInt64(3), r.GetString(4)), cancel);
            }
            catch (PostgresException e) { slowNote = e.MessageText; }

        int? walFiles = null;
        long? walBytes = null;
        try
        {
            await using var cmd = new NpgsqlCommand("select count(*)::int, coalesce(sum(size), 0)::bigint from pg_ls_waldir()", c);
            await using var r = await cmd.ExecuteReaderAsync(cancel);
            if (await r.ReadAsync(cancel)) (walFiles, walBytes) = (r.GetInt32(0), r.GetInt64(1));
        }
        catch (PostgresException) { /* needs pg_monitor */ }

        CheckpointInfo? checkpoints = null;
        try
        {
            await using var cmd = new NpgsqlCommand(
                "select num_timed, num_requested, write_time, buffers_written, stats_reset from pg_stat_checkpointer", c);
            await using var r = await cmd.ExecuteReaderAsync(cancel);
            if (await r.ReadAsync(cancel))
                checkpoints = new(r.GetInt64(0), r.GetInt64(1), TimeSpan.FromMilliseconds(r.GetDouble(2)), r.GetInt64(3),
                    r.IsDBNull(4) ? null : r.GetFieldValue<DateTimeOffset>(4));
        }
        catch (PostgresException) { /* before PostgreSQL 17 */ }

        var comment = await TextAsync(c, "select shobj_description(oid, 'pg_database') from pg_database where datname = current_database()", cancel);

        return new(schemas, states, idleTx, running, hit, deadlocks, commits, rollbacks, temp, since, vacuum, slow, slowNote,
            walFiles, walBytes, checkpoints, comment == GoLiveComment);
    }

    /// <summary>Asks PostgreSQL to stop one query (the connection stays). False when it was already done.</summary>
    public static async Task<bool> CancelAsync(NpgsqlConnection c, int pid, CancellationToken cancel = default)
    {
        await using var cmd = new NpgsqlCommand(
            "select pg_cancel_backend(pid) from pg_stat_activity where pid = @pid and datname = current_database()", c);
        cmd.Parameters.AddWithValue("pid", pid);
        return await cmd.ExecuteScalarAsync(cancel) is true;
    }

    private static string? Str(NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    private static async Task<List<T>> ListAsync<T>(NpgsqlConnection c, string sql, Func<NpgsqlDataReader, T> read, CancellationToken cancel)
    {
        await using var cmd = new NpgsqlCommand(sql, c);
        await using var r = await cmd.ExecuteReaderAsync(cancel);
        var list = new List<T>();
        while (await r.ReadAsync(cancel)) list.Add(read(r));
        return list;
    }

    private static async Task<T?> ValueAsync<T>(NpgsqlConnection c, string sql, CancellationToken cancel) where T : struct
    {
        await using var cmd = new NpgsqlCommand(sql, c);
        await using var r = await cmd.ExecuteReaderAsync(cancel);
        return await r.ReadAsync(cancel) && !r.IsDBNull(0) ? r.GetFieldValue<T>(0) : null;
    }

    private static async Task<string?> TextAsync(NpgsqlConnection c, string sql, CancellationToken cancel)
    {
        await using var cmd = new NpgsqlCommand(sql, c);
        await using var r = await cmd.ExecuteReaderAsync(cancel);
        return await r.ReadAsync(cancel) && !r.IsDBNull(0) ? r.GetString(0) : null;
    }
}
