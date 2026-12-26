using System.Globalization;
using System.Text.Json;

namespace Lockte.Web.Monitoring;

public enum BackupState { NotConfigured, Missing, Ok, Stale }

public sealed record BackupFile(string Name, long SizeBytes, DateTimeOffset WrittenAt);

/// <summary>The last dump backup.sh made (<c>status/last-run.json</c>): ok or the error, how long it took.</summary>
public sealed record BackupRun(DateTimeOffset At, bool Ok, string? Kind, string? File, long? Bytes, int? Seconds, string? Error);

/// <summary>The last weekly restore test (<c>status/restore-test.json</c>): the newest dump restored and counted against the live tables.</summary>
public sealed record RestoreTest(DateTimeOffset At, bool Ok, string? File, int? Tables, long? Rows, int? Seconds, string? Error, string? Mismatches);

public enum CopyState { NotSetUp, NoResult, Failed, Stale, Ok }

/// <summary>One copy off this server — <c>nas</c>, <c>vm</c> (the whole VM, on the NAS) or <c>drive</c> (Google Drive) — as its last
/// status file says. <see cref="Expected"/> when its compose profile is on: only then a missing or bad result is a problem.</summary>
public sealed record CopyStatus(string Key, bool Expected, DateTimeOffset? At, bool Ok, string? File, string? Error)
{
    /// <summary>The dumps go out daily at least; the VM once a week.</summary>
    public TimeSpan StaleAfter => Key == "vm" ? TimeSpan.FromDays(8) : BackupStatus.StaleAfter;

    public CopyState State(DateTimeOffset now)
        => !Expected ? CopyState.NotSetUp
            : At is null ? CopyState.NoResult
            : !Ok ? CopyState.Failed
            : now - At > StaleAfter ? CopyState.Stale
            : CopyState.Ok;
}

/// <summary>The nightly dumps the <c>backup</c> container writes (<c>backups/lockte-*.dump</c>, mounted read-only into the app).</summary>
public sealed record BackupStatus(BackupState State, string? Folder, BackupFile? Latest, int Count, long TotalBytes)
{
    /// <summary>A nightly backup older than this is late (one missed night plus a little slack).</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(26);

    /// <summary>A restore test older than this is late (weekly plus a day).</summary>
    public static readonly TimeSpan RestoreTestStaleAfter = TimeSpan.FromDays(8);

    public IReadOnlyList<BackupFile> Files { get; init; } = [];
    public BackupRun? LastRun { get; init; }
    public RestoreTest? LastRestoreTest { get; init; }
    public IReadOnlyList<CopyStatus> Copies { get; init; } = [];

    /// <param name="profiles">The server's <c>COMPOSE_PROFILES</c> ("tunnel,nas"): which copies off this server to expect.</param>
    public static BackupStatus Read(string? folder, DateTimeOffset now, string? profiles = null)
        => ReadDumps(folder, now) with { Copies = string.IsNullOrWhiteSpace(folder) ? [] : ReadCopies(folder, profiles) };

    private static IReadOnlyList<CopyStatus> ReadCopies(string folder, string? profiles)
    {
        var on = (profiles ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        CopyStatus Copy(string key, string profile, params string[] path)
        {
            var expected = on.Contains(profile);
            return ReadJson(Path.Combine([folder, "status", .. path]), j => new CopyStatus(
                       key, expected, Date(j, "at"), Bool(j, "ok"), Text(j, "file"), Text(j, "error")))
                   ?? new CopyStatus(key, expected, null, false, null, null);
        }
        return [Copy("nas", "nas", "nas", "offsite.json"), Copy("vm", "nas", "nas", "vm.json"), Copy("drive", "offsite", "offsite.json")];
    }

    private static BackupStatus ReadDumps(string? folder, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(folder)) return new(BackupState.NotConfigured, null, null, 0, 0);
        if (!Directory.Exists(folder)) return new(BackupState.Missing, folder, null, 0, 0);
        var files = new DirectoryInfo(folder).GetFiles("*.dump")
            .Select(f => new BackupFile(f.Name, f.Length, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero)))
            .OrderByDescending(f => f.WrittenAt).ToList();
        var status = Path.Combine(folder, "status");
        var run = ReadJson(Path.Combine(status, "last-run.json"), j => new BackupRun(
            Date(j, "at") ?? default, Bool(j, "ok"), Text(j, "kind"), Text(j, "file"), Long(j, "bytes"), (int?)Long(j, "seconds"), Text(j, "error")));
        var test = ReadJson(Path.Combine(status, "restore-test.json"), j => new RestoreTest(
            Date(j, "at") ?? default, Bool(j, "ok"), Text(j, "file"), (int?)Long(j, "tables"), Long(j, "rows"), (int?)Long(j, "seconds"),
            Text(j, "error"), Text(j, "mismatches")));
        if (files.Count == 0) return new(BackupState.Missing, folder, null, 0, 0) { LastRun = run, LastRestoreTest = test };
        var latest = files[0];
        var state = now - latest.WrittenAt > StaleAfter ? BackupState.Stale : BackupState.Ok;
        return new(state, folder, latest, files.Count, files.Sum(f => f.SizeBytes)) { Files = files, LastRun = run, LastRestoreTest = test };
    }

    /// <summary>When the next nightly dump starts (<c>BACKUP_AT</c>, local time "HH:mm"), or null when not known.</summary>
    public static DateTimeOffset? NextRun(string? backupAt, DateTimeOffset now)
    {
        if (!TimeOnly.TryParseExact(backupAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)) return null;
        var local = now.ToLocalTime();
        var today = new DateTimeOffset(local.Date + at.ToTimeSpan(), local.Offset);
        return today > local ? today : today.AddDays(1);
    }

    private static T? ReadJson<T>(string path, Func<JsonElement, T> read) where T : class
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return read(doc.RootElement);
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    private static string? Text(JsonElement j, string name)
        => j.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;

    private static long? Long(JsonElement j, string name) => j.TryGetProperty(name, out var v) && v.TryGetInt64(out var n) ? n : null;

    private static bool Bool(JsonElement j, string name) => j.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static DateTimeOffset? Date(JsonElement j, string name)
        => Text(j, name) is { } s && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}
