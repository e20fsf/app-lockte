using System.Diagnostics;
using System.Globalization;
using System.IO.Hashing;
using System.Text;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace Lockte.Migration;

/// <summary>
/// The move from SQL Server to PostgreSQL: copies every table of the LOCKTE database as it is (ids, history, users and
/// their passwords, document numbers) from the SQL Server database into an empty PostgreSQL database that the web app has
/// already created (its migrations), then checks every row of every table on both sides.
/// <para>
/// Only SELECTs are sent to SQL Server. On PostgreSQL the tables are emptied first (the reference rows the migrations seeded
/// are replaced by the real ones), so a run can be repeated — but never on a database people work in: the go-live flag
/// (<see cref="GoLiveGuard"/>) stops it, and <c>--confirm</c> must name the target database.
/// </para>
/// <code>
/// Lockte.Migration copy-sqlserver --from "Server=…;Database=Lockte;…" --to "Host=…;Database=lockte;…" --confirm lockte --out รายงาน [--verify-only] [--mark-go-live]
/// </code>
/// </summary>
public static class SqlServerCopy
{
    public const string Command = "copy-sqlserver";

    /// <summary>The schemas of the ten DbContexts (ModuleDbContextRegistration).</summary>
    public static readonly string[] Schemas = ["audit", "auth", "report", "org", "hr", "sales", "prod", "purch", "calib", "cash"];

    private const string MigrationsHistory = "__EFMigrationsHistory";

    /// <summary>SQL Server columns that have no PostgreSQL column on purpose: the rowversion became the system column xmin.</summary>
    private static readonly HashSet<string> DroppedSourceColumns = new(StringComparer.OrdinalIgnoreCase) { "RowVersion" };

    public const string Usage = """
        copy-sqlserver --from <SQL Server connection string> --to <PostgreSQL connection string> --confirm <ชื่อฐานข้อมูลปลายทาง> --out <โฟลเดอร์รายงาน>
                       [--verify-only] (เทียบอย่างเดียว ไม่คัดลอก)  [--mark-go-live] (ตั้งธงเปิดใช้งานจริงหลังเทียบผ่าน)
        """;

    public sealed record Options(string From, string To, string Confirm, string Out, bool VerifyOnly, bool MarkGoLive);

    public static (Options? Options, string? Error) Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Count; i++)
        {
            var name = args[i];
            if (!name.StartsWith("--", StringComparison.Ordinal)) return (null, $"ไม่รู้จัก '{name}'");
            if (name is "--verify-only" or "--mark-go-live") { flags.Add(name); continue; }
            if (i + 1 >= args.Count) return (null, $"{name} ต้องมีค่า");
            values[name[2..]] = args[++i];
        }
        foreach (var required in new[] { "from", "to", "confirm", "out" })
            if (string.IsNullOrWhiteSpace(values.GetValueOrDefault(required))) return (null, $"ไม่ได้ระบุ --{required}");
        try
        {
            var target = new NpgsqlConnectionStringBuilder(values["to"]).Database;
            if (!string.Equals(target, values["confirm"], StringComparison.Ordinal))
                return (null, $"--confirm '{values["confirm"]}' ไม่ตรงกับฐานข้อมูลปลายทาง '{target}'");
            _ = new SqlConnectionStringBuilder(values["from"]);
        }
        catch (ArgumentException e) { return (null, $"connection string ไม่ถูกต้อง: {e.Message}"); }
        return (new Options(values["from"], values["to"], values["confirm"], values["out"], flags.Contains("--verify-only"), flags.Contains("--mark-go-live")), null);
    }

    public sealed record Column(string Name, string Type, bool Nullable, bool HasDefault, bool Identity);

    public sealed record Table(string Schema, string Name, IReadOnlyList<Column> Columns, IReadOnlyList<string> Key)
    {
        public string Pg => $"\"{Schema}\".\"{Name}\"";
        public string Sql => $"[{Schema}].[{Name}]";
        public override string ToString() => $"{Schema}.{Name}";
    }

    public sealed record TableResult(string Table, long SourceRows, long TargetRows, long Mismatched, IReadOnlyList<string> Samples, TimeSpan Elapsed)
    {
        public bool Ok => SourceRows == TargetRows && Mismatched == 0;
    }

    public static async Task<int> RunAsync(Options options, Action<string> log)
    {
        var started = Stopwatch.StartNew();
        await GoLiveGuard.EnsureNotLiveAsync(options.To);
        var target = await ReadTargetAsync(options.To);
        if (target.Count == 0)
        {
            log("ฐานข้อมูลปลายทางยังไม่มีตาราง — เปิดเว็บแอปกับฐานข้อมูลนี้หนึ่งครั้งก่อน (แอปสร้างตารางเอง)");
            return 1;
        }
        var source = await ReadSourceAsync(options.From);
        var (plan, problems, notes) = Match(target, source);
        foreach (var note in notes) log("หมายเหตุ: " + note);
        if (problems.Count > 0)
        {
            foreach (var problem in problems) log("ไม่ตรงกัน: " + problem);
            log("โครงสร้างสองฝั่งไม่ตรงกัน — ไม่ได้คัดลอกอะไร (SQL Server ต้องเป็นรุ่นเดียวกับที่โค้ดนี้แปลงมา)");
            return 1;
        }
        log($"SQL Server รุ่น: {await SourceMigrationAsync(options.From)}");

        if (!options.VerifyOnly)
        {
            await CopyAsync(options, plan, log);
            await ResetIdentitiesAsync(options.To, plan);
        }

        var results = new List<TableResult>();
        foreach (var table in plan)
        {
            var result = await VerifyAsync(options, table);
            results.Add(result);
            log($"{table,-45} ต้นทาง {result.SourceRows,8:N0}  ปลายทาง {result.TargetRows,8:N0}  {(result.Ok ? "ตรง" : $"ไม่ตรง {result.Mismatched:N0} แถว")}");
        }
        var ok = results.All(r => r.Ok);
        WriteReport(options, results, notes, ok, started.Elapsed);
        log($"รวม {results.Count} ตาราง {results.Sum(r => r.SourceRows):N0} แถว — {(ok ? "ตรงกันทุกแถว" : "มีที่ไม่ตรง ดูรายงาน")} ({started.Elapsed:hh\\:mm\\:ss})");

        if (ok && options.MarkGoLive)
        {
            await GoLiveGuard.MarkAsync(options.To);
            log($"ตั้งธง {GoLiveGuard.Property} บนฐานข้อมูล {options.Confirm} แล้ว");
        }
        return ok ? 0 : 1;
    }

    // ---- the two catalogs -------------------------------------------------------------------------------------------

    private static async Task<List<Table>> ReadTargetAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var columns = new List<(string Schema, string Table, Column Column)>();
        await using (var command = new NpgsqlCommand("""
            SELECT c.table_schema, c.table_name, c.column_name, c.udt_name, c.is_nullable = 'YES', c.column_default IS NOT NULL, c.is_identity = 'YES'
            FROM information_schema.columns c
            JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name AND t.table_type = 'BASE TABLE'
            WHERE c.table_schema = ANY(@schemas) AND c.table_name <> @history
            ORDER BY c.table_schema, c.table_name, c.ordinal_position
            """, connection))
        {
            command.Parameters.AddWithValue("schemas", Schemas);
            command.Parameters.AddWithValue("history", MigrationsHistory);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                columns.Add((reader.GetString(0), reader.GetString(1),
                    new Column(reader.GetString(2), reader.GetString(3), reader.GetBoolean(4), reader.GetBoolean(5), reader.GetBoolean(6))));
        }
        var keys = new Dictionary<(string, string), List<string>>();
        await using (var command = new NpgsqlCommand("""
            SELECT k.table_schema, k.table_name, k.column_name
            FROM information_schema.table_constraints t
            JOIN information_schema.key_column_usage k ON k.constraint_schema = t.constraint_schema AND k.constraint_name = t.constraint_name
            WHERE t.constraint_type = 'PRIMARY KEY' AND t.table_schema = ANY(@schemas)
            ORDER BY k.table_schema, k.table_name, k.ordinal_position
            """, connection))
        {
            command.Parameters.AddWithValue("schemas", Schemas);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var key = (reader.GetString(0), reader.GetString(1));
                if (!keys.TryGetValue(key, out var list)) keys[key] = list = [];
                list.Add(reader.GetString(2));
            }
        }
        return columns.GroupBy(c => (c.Schema, c.Table))
            .Select(g => new Table(g.Key.Schema, g.Key.Table, g.Select(c => c.Column).ToList(), keys.GetValueOrDefault(g.Key) ?? []))
            .ToList();
    }

    private static async Task<Dictionary<(string Schema, string Table), Dictionary<string, string>>> ReadSourceAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"""
            SELECT c.TABLE_SCHEMA, c.TABLE_NAME, c.COLUMN_NAME, c.DATA_TYPE
            FROM INFORMATION_SCHEMA.COLUMNS c
            JOIN INFORMATION_SCHEMA.TABLES t ON t.TABLE_SCHEMA = c.TABLE_SCHEMA AND t.TABLE_NAME = c.TABLE_NAME AND t.TABLE_TYPE = 'BASE TABLE'
            WHERE c.TABLE_SCHEMA IN ({string.Join(", ", Schemas.Select(s => $"'{s}'"))}) AND c.TABLE_NAME <> '{MigrationsHistory}'
            """, connection);
        var tables = new Dictionary<(string, string), Dictionary<string, string>>(new CaseInsensitivePair());
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var key = (reader.GetString(0), reader.GetString(1));
            if (!tables.TryGetValue(key, out var columns)) tables[key] = columns = new(StringComparer.OrdinalIgnoreCase);
            columns[reader.GetString(2)] = reader.GetString(3);
        }
        return tables;
    }

    private static async Task<string> SourceMigrationAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var latest = new List<string>();
        foreach (var schema in Schemas)
        {
            await using var command = new SqlCommand($"IF OBJECT_ID('[{schema}].[{MigrationsHistory}]') IS NOT NULL SELECT MAX(MigrationId) FROM [{schema}].[{MigrationsHistory}]", connection);
            if (await command.ExecuteScalarAsync() is string id) latest.Add($"{schema} {id}");
        }
        return latest.Count == 0 ? "(ไม่มีประวัติ migration)" : string.Join(", ", latest);
    }

    /// <summary>Which columns are copied; anything that would lose data or leave a required column empty is a problem.</summary>
    public static (List<Table> Plan, List<string> Problems, List<string> Notes) Match(
        IReadOnlyList<Table> target, IReadOnlyDictionary<(string Schema, string Table), Dictionary<string, string>> source)
    {
        var plan = new List<Table>();
        var problems = new List<string>();
        var notes = new List<string>();
        var lookup = source.ToDictionary(p => p.Key, p => p.Value, new CaseInsensitivePair());
        foreach (var table in target)
        {
            if (!lookup.TryGetValue((table.Schema, table.Name), out var sourceColumns))
            {
                problems.Add($"{table}: ไม่มีตารางนี้ใน SQL Server");
                continue;
            }
            var copied = new List<Column>();
            foreach (var column in table.Columns)
            {
                if (sourceColumns.ContainsKey(column.Name)) copied.Add(column);
                else if (column.Nullable || column.HasDefault) notes.Add($"{table}.{column.Name}: ไม่มีใน SQL Server — ปล่อยเป็นค่าตั้งต้น");
                else problems.Add($"{table}.{column.Name}: ไม่มีใน SQL Server และห้ามว่าง");
            }
            foreach (var name in sourceColumns.Keys.Where(n => !DroppedSourceColumns.Contains(n) && table.Columns.All(c => !c.Name.Equals(n, StringComparison.OrdinalIgnoreCase))))
                problems.Add($"{table}.{name}: มีใน SQL Server แต่ไม่มีใน PostgreSQL (ข้อมูลจะหาย)");
            if (table.Key.Count == 0) problems.Add($"{table}: ไม่มี primary key (เทียบทีละแถวไม่ได้)");
            plan.Add(table with { Columns = copied });
        }
        foreach (var (schema, name) in lookup.Keys.Where(k => target.All(t => !t.Schema.Equals(k.Item1, StringComparison.OrdinalIgnoreCase) || !t.Name.Equals(k.Item2, StringComparison.OrdinalIgnoreCase))))
            problems.Add($"{schema}.{name}: มีใน SQL Server แต่ไม่มีใน PostgreSQL");
        return (plan, problems, notes);
    }

    // ---- copy ---------------------------------------------------------------------------------------------------------

    private static async Task CopyAsync(Options options, IReadOnlyList<Table> plan, Action<string> log)
    {
        await using var target = new NpgsqlConnection(options.To);
        await target.OpenAsync();
        await using var transaction = await target.BeginTransactionAsync();
        // Foreign keys are not checked while loading (tables go in any order); the source had them, and the row check follows.
        await Execute(target, "SET LOCAL session_replication_role = replica");
        await Execute(target, "TRUNCATE " + string.Join(", ", plan.Select(t => t.Pg)));

        await using var source = new SqlConnection(options.From);
        await source.OpenAsync();
        foreach (var table in plan)
        {
            var watch = Stopwatch.StartNew();
            await using var select = new SqlCommand($"SELECT {string.Join(", ", table.Columns.Select(c => $"[{c.Name}]"))} FROM {table.Sql}", source) { CommandTimeout = 0 };
            await using var reader = await select.ExecuteReaderAsync();
            await using var import = await target.BeginBinaryImportAsync(
                $"COPY {table.Pg} ({string.Join(", ", table.Columns.Select(c => $"\"{c.Name}\""))}) FROM STDIN (FORMAT BINARY)");
            long rows = 0;
            while (await reader.ReadAsync())
            {
                await import.StartRowAsync();
                for (var i = 0; i < table.Columns.Count; i++)
                {
                    var column = table.Columns[i];
                    if (await reader.IsDBNullAsync(i)) { await import.WriteNullAsync(); continue; }
                    await import.WriteAsync(ToPostgres(reader.GetValue(i), column.Type, $"{table}.{column.Name}"), column.Type);
                }
                rows++;
            }
            await import.CompleteAsync();
            log($"คัดลอก {table,-45} {rows,8:N0} แถว  {watch.Elapsed.TotalSeconds,6:N1} วิ");
        }
        await transaction.CommitAsync();
    }

    /// <summary>A SQL Server value as the PostgreSQL column takes it.</summary>
    public static object ToPostgres(object value, string pgType, string where) => (pgType, value) switch
    {
        ("timestamptz", DateTimeOffset v) => v.ToUniversalTime(),
        ("timestamp", DateTime v) => DateTime.SpecifyKind(v, DateTimeKind.Unspecified),
        ("date", DateTime v) => DateOnly.FromDateTime(v),
        ("time", TimeSpan v) => TimeOnly.FromTimeSpan(v),
        ("int2", byte v) => (short)v,
        ("int4", byte or short) => Convert.ToInt32(value, CultureInfo.InvariantCulture),
        ("int8", byte or short or int) => Convert.ToInt64(value, CultureInfo.InvariantCulture),
        ("float8", float v) => (double)v,
        ("citext" or "text" or "varchar" or "bpchar", string v) when v.Contains('\0') => throw new InvalidDataException($"{where}: มีอักขระ NUL ซึ่ง PostgreSQL เก็บไม่ได้"),
        ("timestamptz" or "timestamp" or "date" or "time", _) => throw new InvalidDataException($"{where}: {value.GetType().Name} → {pgType} ไม่รองรับ"),
        _ => value,
    };

    private static async Task ResetIdentitiesAsync(string connectionString, IReadOnlyList<Table> plan)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var table in plan)
            foreach (var column in table.Columns.Where(c => c.Identity))
                await Execute(connection, $"SELECT setval(pg_get_serial_sequence('{table.Pg}', '{column.Name}'), COALESCE(MAX(\"{column.Name}\"), 0) + 1, false) FROM {table.Pg}");
    }

    private static async Task Execute(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 0 };
        await command.ExecuteNonQueryAsync();
    }

    // ---- verify -------------------------------------------------------------------------------------------------------

    /// <summary>Every row on both sides by its primary key: the same keys, and the same values in every copied column.</summary>
    private static async Task<TableResult> VerifyAsync(Options options, Table table)
    {
        var watch = Stopwatch.StartNew();
        var keyIndexes = table.Key.Select(k => table.Columns.ToList().FindIndex(c => c.Name.Equals(k, StringComparison.OrdinalIgnoreCase))).ToArray();

        var sourceRows = new Dictionary<string, ulong>(StringComparer.Ordinal);
        await using (var source = new SqlConnection(options.From))
        {
            await source.OpenAsync();
            await using var select = new SqlCommand($"SELECT {string.Join(", ", table.Columns.Select(c => $"[{c.Name}]"))} FROM {table.Sql}", source) { CommandTimeout = 0 };
            await using var reader = await select.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var (key, hash) = Fingerprint(reader, table, keyIndexes, fromSqlServer: true);
                sourceRows[key] = hash;
            }
        }

        long targetCount = 0, mismatched = 0;
        var samples = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        await using (var target = new NpgsqlConnection(options.To))
        {
            await target.OpenAsync();
            await using var select = new NpgsqlCommand($"SELECT {string.Join(", ", table.Columns.Select(c => $"\"{c.Name}\""))} FROM {table.Pg}", target) { CommandTimeout = 0 };
            await using var reader = await select.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                targetCount++;
                var (key, hash) = Fingerprint(reader, table, keyIndexes, fromSqlServer: false);
                seen.Add(key);
                if (sourceRows.TryGetValue(key, out var expected) && expected == hash) continue;
                mismatched++;
                if (samples.Count < 10) samples.Add($"{key}: {(sourceRows.ContainsKey(key) ? "ค่าต่างกัน" : "ไม่มีใน SQL Server")}");
            }
        }
        foreach (var key in sourceRows.Keys.Where(k => !seen.Contains(k)))
        {
            mismatched++;
            if (samples.Count < 10) samples.Add($"{key}: ไม่มีใน PostgreSQL");
        }
        return new TableResult(table.ToString(), sourceRows.Count, targetCount, mismatched, samples, watch.Elapsed);
    }

    private static (string Key, ulong Hash) Fingerprint(System.Data.Common.DbDataReader reader, Table table, int[] keyIndexes, bool fromSqlServer)
    {
        var text = new StringBuilder();
        var values = new string[table.Columns.Count];
        for (var i = 0; i < table.Columns.Count; i++)
        {
            values[i] = reader.IsDBNull(i) ? "␀" : Canonical(fromSqlServer ? ToPostgres(reader.GetValue(i), table.Columns[i].Type, "") : reader.GetValue(i));
            text.Append(values[i]).Append('␟');
        }
        var key = string.Join("|", keyIndexes.Select(i => i < 0 ? "?" : values[i].ToUpperInvariant())); // keys compare as citext does
        return (key, XxHash64.HashToUInt64(Encoding.UTF8.GetBytes(text.ToString())));
    }

    /// <summary>One spelling per value on both sides. Times to the microsecond: PostgreSQL keeps no finer (SQL Server kept 100 ns).</summary>
    public static string Canonical(object value) => value switch
    {
        DateTimeOffset v => (v.UtcTicks / 10).ToString(CultureInfo.InvariantCulture),
        DateTime v => (v.Ticks / 10).ToString(CultureInfo.InvariantCulture),
        DateOnly v => v.DayNumber.ToString(CultureInfo.InvariantCulture),
        TimeOnly v => (v.Ticks / 10).ToString(CultureInfo.InvariantCulture),
        TimeSpan v => (v.Ticks / 10).ToString(CultureInfo.InvariantCulture),
        decimal v => v.ToString("0.############################", CultureInfo.InvariantCulture),
        double v => v.ToString("R", CultureInfo.InvariantCulture),
        float v => v.ToString("R", CultureInfo.InvariantCulture),
        byte[] v => Convert.ToBase64String(v),
        bool v => v ? "1" : "0",
        IFormattable v => v.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };

    private static void WriteReport(Options options, IReadOnlyList<TableResult> results, IReadOnlyList<string> notes, bool ok, TimeSpan elapsed)
    {
        Directory.CreateDirectory(options.Out);
        var md = new StringBuilder();
        md.AppendLine($"# คัดลอก SQL Server → PostgreSQL ({DateTime.Now:yyyy-MM-dd HH:mm})").AppendLine();
        md.AppendLine($"- ต้นทาง: {Describe(new SqlConnectionStringBuilder(options.From))}");
        var to = new NpgsqlConnectionStringBuilder(options.To);
        md.AppendLine($"- ปลายทาง: {to.Host}:{to.Port} / {to.Database}");
        md.AppendLine($"- {(options.VerifyOnly ? "เทียบอย่างเดียว" : "คัดลอกแล้วเทียบ")} ใช้เวลา {elapsed:hh\\:mm\\:ss}");
        md.AppendLine($"- ผล: **{(ok ? "ตรงกันทุกแถว" : "มีที่ไม่ตรง")}** — {results.Count} ตาราง {results.Sum(r => r.SourceRows):N0} แถว").AppendLine();
        md.AppendLine("| ตาราง | SQL Server | PostgreSQL | ไม่ตรง | ผล |").AppendLine("|---|---:|---:|---:|---|");
        foreach (var r in results)
            md.AppendLine($"| {r.Table} | {r.SourceRows:N0} | {r.TargetRows:N0} | {r.Mismatched:N0} | {(r.Ok ? "ตรง" : "**ไม่ตรง**")} |");
        foreach (var r in results.Where(r => r.Samples.Count > 0))
        {
            md.AppendLine().AppendLine($"## {r.Table}");
            foreach (var sample in r.Samples) md.AppendLine($"- {sample}");
        }
        if (notes.Count > 0)
        {
            md.AppendLine().AppendLine("## หมายเหตุ");
            foreach (var note in notes) md.AppendLine($"- {note}");
        }
        File.WriteAllText(Path.Combine(options.Out, "copy-sqlserver.md"), md.ToString(), new UTF8Encoding(true));
    }

    private static string Describe(SqlConnectionStringBuilder b) => $"{b.DataSource} / {b.InitialCatalog}";

    private sealed class CaseInsensitivePair : IEqualityComparer<(string, string)>
    {
        public bool Equals((string, string) x, (string, string) y)
            => string.Equals(x.Item1, y.Item1, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Item2, y.Item2, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string, string) obj)
            => HashCode.Combine(obj.Item1.ToUpperInvariant(), obj.Item2.ToUpperInvariant());
    }
}
