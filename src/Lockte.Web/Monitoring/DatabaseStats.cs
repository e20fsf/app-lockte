using Npgsql;

namespace Lockte.Web.Monitoring;

public sealed record TableSize(string Schema, string Table, long SizeBytes, long Rows);

public sealed record DatabaseStats(
    string Name, string Version, long SizeBytes, int Connections, int MaxConnections, DateTimeOffset StartedAt,
    IReadOnlyList<TableSize> LargestTables)
{
    public static async Task<DatabaseStats> ReadAsync(string connectionString, CancellationToken cancel = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancel);
        return await ReadAsync(connection, cancel);
    }

    public static async Task<DatabaseStats> ReadAsync(NpgsqlConnection connection, CancellationToken cancel = default)
    {
        await using var info = new NpgsqlCommand("""
            select current_database(), split_part(current_setting('server_version'), ' ', 1), pg_database_size(current_database()),
                   (select count(*)::int from pg_stat_activity where datname = current_database()),
                   current_setting('max_connections')::int, pg_postmaster_start_time()
            """, connection);
        await using var reader = await info.ExecuteReaderAsync(cancel);
        await reader.ReadAsync(cancel);
        var name = reader.GetString(0);
        var version = reader.GetString(1);
        var size = reader.GetInt64(2);
        var connections = reader.GetInt32(3);
        var max = reader.GetInt32(4);
        var started = reader.GetFieldValue<DateTimeOffset>(5);
        await reader.CloseAsync();

        await using var tables = new NpgsqlCommand("""
            select schemaname, relname, pg_total_relation_size(relid), n_live_tup
            from pg_stat_user_tables order by 3 desc, 1, 2 limit 10
            """, connection);
        var largest = new List<TableSize>();
        await using var rows = await tables.ExecuteReaderAsync(cancel);
        while (await rows.ReadAsync(cancel))
            largest.Add(new TableSize(rows.GetString(0), rows.GetString(1), rows.GetInt64(2), rows.GetInt64(3)));

        return new DatabaseStats(name, version, size, connections, max, started.ToLocalTime(), largest);
    }
}
