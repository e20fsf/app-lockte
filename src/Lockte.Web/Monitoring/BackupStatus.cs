namespace Lockte.Web.Monitoring;

public enum BackupState { NotConfigured, Missing, Ok, Stale }

public sealed record BackupFile(string Name, long SizeBytes, DateTimeOffset WrittenAt);

/// <summary>The nightly dumps the <c>backup</c> container writes (<c>backups/lockte-*.dump</c>, mounted read-only into the app).</summary>
public sealed record BackupStatus(BackupState State, string? Folder, BackupFile? Latest, int Count, long TotalBytes)
{
    /// <summary>A nightly backup older than this is late (one missed night plus a little slack).</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(26);

    public static BackupStatus Read(string? folder, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(folder)) return new(BackupState.NotConfigured, null, null, 0, 0);
        if (!Directory.Exists(folder)) return new(BackupState.Missing, folder, null, 0, 0);
        var files = new DirectoryInfo(folder).GetFiles("*.dump")
            .Select(f => new BackupFile(f.Name, f.Length, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero)))
            .OrderByDescending(f => f.WrittenAt).ToList();
        if (files.Count == 0) return new(BackupState.Missing, folder, null, 0, 0);
        var latest = files[0];
        var state = now - latest.WrittenAt > StaleAfter ? BackupState.Stale : BackupState.Ok;
        return new(state, folder, latest, files.Count, files.Sum(f => f.SizeBytes));
    }
}
