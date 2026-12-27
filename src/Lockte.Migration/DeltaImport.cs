using System.Text;
using Npgsql;
using NpgsqlTypes;

namespace Lockte.Migration;

/// <summary>
/// Adds to a database that people work in what changed in Access since the last migration (พนักงาน, ผลผลิต, สต็อก only). Three databases: <c>base</c> = the files of the last migration,
/// loaded into a scratch database; <c>new</c> = today's files, loaded the same way; <c>to</c> = the database to add to. Only what differs between base and new is looked at, rows are matched by
/// their business keys (ids differ between databases), and a row is written only if <c>to</c> still has what base had. Anything keyed or changed on the web is reported and left alone;
/// nothing is ever deleted. ORDER, deliveries and QA specs are not handled.
/// </summary>
public static class DeltaImport
{
    public const string Command = "delta";
    public const string Usage = "Lockte.Migration delta --base <ฐานจากไฟล์ครั้งก่อน> --new <ฐานจากไฟล์ใหม่> --to <ฐานปลายทาง> --out <folder> [--apply <ชื่อฐานปลายทาง>]  (ไม่ใส่ --apply = ลองดูเฉยๆ ไม่เขียน)";

    private const string Marker = "import-access";
    private static readonly string[] Audit = ["Id", "CreatedBy", "CreatedAt", "UpdatedBy", "UpdatedAt"];
    private static readonly HashSet<string> ImportUsers = ["migration", Marker];
    private static readonly HashSet<string> RunTimes = ["StockedAt", "TimeCalculatedAt", "PayCalculatedAt"]; // set by the run itself: only "set or not" is data

    /// <summary>Tables in the order their parents come first, each with its business key.</summary>
    private static readonly (string Table, string[] Key)[] Tables =
    [
        ("org.Sections", ["Name"]), ("org.Departments", ["Code"]), ("org.Shifts", ["Code"]), ("org.Machines", ["Code"]),
        ("hr.Employees", ["Code"]), ("org.DepartmentShifts", ["DepartmentId", "ShiftId"]),
        ("prod.BrakeTypes", ["Code"]), ("prod.ProductTypes", ["Name"]), ("prod.ProductModels", ["Name"]), ("prod.ProductGroups", ["Pattern"]),
        ("prod.Molds", ["Code"]), ("prod.Products", ["Code"]), ("prod.MoldUsages", ["MoldId", "Day", "IsOpening"]), ("prod.MoldCutoffs", ["CutDate", "MoldId"]),
        ("hr.WorkTimes", ["EmployeeId", "Date", "Type"]), ("hr.OvertimeSheetEntries", ["WorkTimeId"]), ("hr.Leaves", ["EmployeeId", "FromDate", "ToDate", "FromTime"]),
        ("hr.Absences", ["EmployeeId", "Date"]), ("hr.MissedScans", ["EmployeeId", "Date", "Time"]), ("hr.Warnings", ["EmployeeId", "Date", "Level"]),
        ("hr.PayPeriods", ["FromDate"]), ("hr.PayResults", ["PayPeriodId", "EmployeeId"]), ("hr.PayPeriodTimeTotals", ["PayPeriodId", "EmployeeId"]),
        ("hr.PublicHolidays", ["Date"]), ("hr.WeeklyHolidays", ["Date"]), ("hr.WelfareRates", ["StartDate"]), ("hr.LeaveEntitlements", ["StartDate"]),
        ("hr.BonusRuns", ["FromDate", "ToDate", "DepartmentId"]), ("hr.BonusResults", ["BonusRunId", "EmployeeId"]),
        ("prod.ProductionReports", ["ReportNo"]), ("prod.ProductionReportLines", ["ProductionReportId", "LineNo"]), ("prod.StockEntries", ["Date", "DocumentNo", "Kind", "LineNo"]),
    ];

    /// <summary>Columns that hold an id of another table (with or without a foreign key).</summary>
    private static readonly Dictionary<string, string> References = new()
    {
        ["SectionId"] = "org.Sections", ["DepartmentId"] = "org.Departments", ["ShiftId"] = "org.Shifts", ["MachineId"] = "org.Machines",
        ["EmployeeId"] = "hr.Employees", ["HeadEmployeeId"] = "hr.Employees", ["SupervisorEmployeeId"] = "hr.Employees",
        ["BrakeTypeId"] = "prod.BrakeTypes", ["ProductTypeId"] = "prod.ProductTypes", ["ModelId"] = "prod.ProductModels", ["MoldId"] = "prod.Molds", ["ProductId"] = "prod.Products",
        ["CustomerId"] = "sales.Customers", ["WorkTimeId"] = "hr.WorkTimes", ["PayPeriodId"] = "hr.PayPeriods", ["BonusRunId"] = "hr.BonusRuns", ["ProductionReportId"] = "prod.ProductionReports",
    };

    private sealed record Row(long Id, Dictionary<string, string?> Values, string Content, bool Imported);

    /// <summary>One database: its rows by table and key, and the business key behind every id that other rows point at.</summary>
    private sealed class Side(NpgsqlConnection connection)
    {
        public readonly Dictionary<string, Dictionary<long, string>> KeyOfId = [];
        public readonly Dictionary<string, Dictionary<string, long>> IdOfKey = [];

        public void Remember(string table, long id, string key)
        {
            if (!KeyOfId.TryGetValue(table, out var keys)) { KeyOfId[table] = keys = []; IdOfKey[table] = []; }
            keys[id] = key;
            IdOfKey[table].TryAdd(key, id);
        }

        public async Task<(List<string> Columns, Dictionary<string, List<Row>> Rows)> ReadAsync(string table, string[] key)
        {
            var columns = new List<string>();
            await using (var command = new NpgsqlCommand("SELECT column_name::text FROM information_schema.columns WHERE table_schema = @s AND table_name = @t ORDER BY ordinal_position", connection))
            {
                var parts = table.Split('.');
                command.Parameters.AddWithValue("s", parts[0]);
                command.Parameters.AddWithValue("t", parts[1]);
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) columns.Add(reader.GetString(0));
            }
            var rows = new Dictionary<string, List<Row>>();
            await using (var command = new NpgsqlCommand($"SELECT {string.Join(", ", columns.Select(c => $"\"{c}\"::text"))} FROM {Quote(table)} ORDER BY \"Id\"", connection))
            {
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var values = new Dictionary<string, string?>();
                    for (var i = 0; i < columns.Count; i++)
                    {
                        var value = reader.IsDBNull(i) ? null : reader.GetString(i);
                        if (value is not null && References.TryGetValue(columns[i], out var parent) && long.TryParse(value, out var parentId))
                            value = KeyOfId.GetValueOrDefault(parent)?.GetValueOrDefault(parentId) ?? (parentId == 0 ? "0" : $"?{parentId}");
                        values[columns[i]] = value;
                    }
                    var id = long.Parse(values["Id"]!);
                    var rowKey = string.Join(" | ", key.Select(c => values[c] ?? "-"));
                    var content = string.Join("\u001f", columns.Where(c => !Audit.Contains(c)).Select(c => RunTimes.Contains(c) ? (values[c] is null ? "-" : "set") : values[c] ?? "\u0000"));
                    var imported = ImportUsers.Contains(values.GetValueOrDefault("CreatedBy") ?? "migration") && (ImportUsers.Contains(values.GetValueOrDefault("UpdatedBy") ?? "migration") || values.GetValueOrDefault("UpdatedBy") == "");
                    if (!rows.TryGetValue(rowKey, out var group)) rows[rowKey] = group = [];
                    group.Add(new Row(id, values, content, imported));
                    Remember(table, id, rowKey);
                }
            }
            return (columns, rows);
        }

        public async Task<List<(string Table, long Id, string Name)>> CustomersAsync()
        {
            var list = new List<(string, long, string)>();
            await using var command = new NpgsqlCommand("SELECT \"Id\", \"Code\" FROM sales.\"Customers\"", connection);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) list.Add(("sales.Customers", reader.GetInt32(0), reader.GetString(1)));
            return list;
        }
    }

    private static string Quote(string table) => string.Join('.', table.Split('.').Select(p => $"\"{p}\""));

    private static bool Same(List<Row> a, List<Row> b) => a.Count == b.Count && a.Select(r => r.Content).Order().SequenceEqual(b.Select(r => r.Content).Order());

    public static async Task<int> RunAsync(IReadOnlyList<string> args, Action<string> print)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i + 1 < args.Count; i += 2) values[args[i].TrimStart('-')] = args[i + 1];
        if (args.Count % 2 != 0 || !new[] { "base", "new", "to", "out" }.All(values.ContainsKey)) { print(Usage); return 2; }

        await using var baseConnection = new NpgsqlConnection(values["base"]);
        await using var newConnection = new NpgsqlConnection(values["new"]);
        await using var target = new NpgsqlConnection(values["to"]);
        await baseConnection.OpenAsync();
        await newConnection.OpenAsync();
        await target.OpenAsync();
        var apply = values.GetValueOrDefault("apply");
        if (apply is not null && apply != target.Database) { print($"--apply ต้องตรงกับชื่อฐานปลายทาง ({target.Database})"); return 2; }

        await using var transaction = await target.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        Side baseSide = new(baseConnection), newSide = new(newConnection), toSide = new(target);
        foreach (var side in new[] { baseSide, newSide, toSide })
            foreach (var (table, id, name) in await side.CustomersAsync()) side.Remember(table, id, name);

        var notes = new List<string> { "table,key,result,detail" };
        var heldReports = new HashSet<string>(); // ReportNo of reports the web holds: their lines and stock stay out
        var summary = new StringBuilder();
        foreach (var (table, key) in Tables)
        {
            var (columns, before) = await baseSide.ReadAsync(table, key);
            var (_, after) = await newSide.ReadAsync(table, key);
            var (_, current) = await toSide.ReadAsync(table, key);
            int added = 0, updated = 0, already = 0, conflict = 0, removed = 0;
            void Note(string rowKey, string result, string detail) => notes.Add(string.Join(',', new[] { table, rowKey, result, detail }.Select(v => $"\"{v.Replace("\"", "\"\"").Replace('\u001f', ';').Replace('\u0000', ' ')}\"")));

            foreach (var rowKey in before.Keys.Union(after.Keys).Order(StringComparer.Ordinal))
            {
                var was = before.GetValueOrDefault(rowKey) ?? [];
                var now = after.GetValueOrDefault(rowKey) ?? [];
                if (Same(was, now)) continue;
                var here = current.GetValueOrDefault(rowKey) ?? [];
                if (Same(here, now)) { already += now.Count; continue; }

                var report = table switch
                {
                    "prod.ProductionReportLines" => (now.FirstOrDefault() ?? was[0]).Values["ProductionReportId"],
                    "prod.StockEntries" => (now.FirstOrDefault() ?? was[0]).Values["DocumentNo"],
                    _ => null,
                };
                if (report is not null && heldReports.Contains(report)) { conflict += now.Count; Note(rowKey, "ชน", $"ใบรายงาน {report} มีบนเว็บเป็นคนละใบ"); continue; }

                if (now.Count == 0) { removed += was.Count; Note(rowKey, "Access ลบ ไม่ลบบนเว็บ", was[0].Content); continue; }
                if (!Same(here, was) || here.Any(r => !r.Imported))
                {
                    conflict += now.Count;
                    Note(rowKey, "ชน", $"บนเว็บ: {string.Join(" / ", here.Select(r => r.Content))} ── Access ใหม่: {string.Join(" / ", now.Select(r => r.Content))}");
                    if (table == "prod.ProductionReports") heldReports.Add(rowKey);
                    continue;
                }

                var additions = now.ToList();
                var gone = was.ToList();
                foreach (var row in was)
                    if (additions.FirstOrDefault(r => r.Content == row.Content) is { } match) { additions.Remove(match); gone.Remove(row); }

                if (gone.Count == 0) { foreach (var row in additions) if (await WriteAsync(row, null)) added++; }
                else if (was.Count == 1 && now.Count == 1) { if (await WriteAsync(now[0], here[0])) updated++; }
                else { conflict += now.Count; Note(rowKey, "ชน", "คีย์เดียวกันหลายแถวและเปลี่ยนหลายแถว ต้องดูเอง"); }

                async Task<bool> WriteAsync(Row row, Row? existing)
                {
                    var changed = columns.Where(c => !Audit.Contains(c) && (existing is null || row.Values[c] != existing.Values[c]) && !(existing is not null && RunTimes.Contains(c))).ToList();
                    var parameters = new List<NpgsqlParameter>();
                    foreach (var column in changed)
                    {
                        var value = row.Values[column];
                        if (value is not null && value != "0" && References.TryGetValue(column, out var parent))
                        {
                            if (!toSide.IdOfKey.GetValueOrDefault(parent, []).TryGetValue(value, out var parentId)) { conflict++; Note(rowKey, "ชน", $"ไม่มี {parent} '{value}' ในฐานปลายทาง"); return false; }
                            value = parentId.ToString();
                        }
                        parameters.Add(new NpgsqlParameter($"p{parameters.Count}", NpgsqlDbType.Unknown) { Value = (object?)value ?? DBNull.Value });
                    }
                    var sql = existing is null
                        ? $"INSERT INTO {Quote(table)} ({string.Join(", ", changed.Select(c => $"\"{c}\""))}, \"CreatedBy\", \"CreatedAt\", \"UpdatedBy\", \"UpdatedAt\") VALUES ({string.Join(", ", parameters.Select(p => "@" + p.ParameterName))}, '{Marker}', now(), '{Marker}', now()) RETURNING \"Id\""
                        : $"UPDATE {Quote(table)} SET {string.Join(", ", changed.Select((c, i) => $"\"{c}\" = @p{i}"))}, \"UpdatedBy\" = '{Marker}', \"UpdatedAt\" = now() WHERE \"Id\" = {existing.Id} RETURNING \"Id\"";
                    if (existing is not null && changed.Count == 0) return false;
                    await using var command = new NpgsqlCommand(sql, target, transaction);
                    command.Parameters.AddRange(parameters.ToArray());
                    toSide.Remember(table, Convert.ToInt64(await command.ExecuteScalarAsync()), rowKey);
                    Note(rowKey, existing is null ? "เพิ่ม" : "แก้", existing is null ? "" : string.Join(' ', changed));
                    return true;
                }
            }
            if (added + updated + already + conflict + removed > 0)
                summary.AppendLine($"{table,-28} เพิ่ม {added,6:N0}  แก้ {updated,5:N0}  มีแล้ว {already,5:N0}  ชน {conflict,5:N0}  Access ลบ (ไม่ลบ) {removed,4:N0}");
        }

        if (apply is null) await transaction.RollbackAsync();
        else await transaction.CommitAsync();

        Directory.CreateDirectory(values["out"]);
        var head = apply is null ? "ลองดูเฉยๆ (ไม่ได้เขียน)" : $"เขียนลงฐาน {target.Database} แล้ว";
        await File.WriteAllTextAsync(Path.Combine(values["out"], "delta-summary.txt"), head + Environment.NewLine + summary, new UTF8Encoding(true));
        await File.WriteAllLinesAsync(Path.Combine(values["out"], "delta-rows.csv"), notes, new UTF8Encoding(true));
        print(head);
        print(summary.ToString());
        return 0;
    }
}
