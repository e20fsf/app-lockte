using System.Globalization;

namespace Lockte.Web.Monitoring;

public enum OsUpdateState { NotSetUp, Idle, Requested, Running, Done, Failed }

/// <summary><paramref name="At"/> is when the server last wrote the state; <paramref name="Log"/> the end of its log.</summary>
public sealed record OsUpdateStatus(OsUpdateState State, DateTimeOffset? At = null, string? Log = null)
{
    public bool Busy => State is OsUpdateState.Requested or OsUpdateState.Running;
}

/// <summary>
/// OS updates from /admin/monitor. The app has no rights on the server: it only creates the file <c>request</c>, and the root service of
/// <c>deploy/docker/os-update-setup.sh</c> runs its own fixed commands when that file appears (it never reads what is in it) and writes
/// back into a folder the app can only read.
/// </summary>
public static class OsUpdate
{
    private const int LogLines = 40;
    private static readonly TimeSpan LongestRun = TimeSpan.FromHours(1); // the service stops itself after 45 minutes

    /// <summary>The button is off while a run is waiting or going, and when the server counts nothing to install (an unknown count leaves it on).</summary>
    public static bool CanInstall(OsUpdateStatus status, int? pending) => status.State != OsUpdateState.NotSetUp && !status.Busy && pending != 0;

    public static OsUpdateStatus Read(string? requestPath, string? statusPath, DateTimeOffset now)
    {
        if (ServerMonitor.Blank(requestPath) is null || ServerMonitor.Blank(statusPath) is null || !File.Exists(Path.Combine(statusPath!, "agent")))
            return new(OsUpdateState.NotSetUp);
        try
        {
            var state = OsUpdateState.Idle;
            DateTimeOffset? at = null;
            var file = Path.Combine(statusPath!, "status");
            if (File.Exists(file) && File.ReadAllText(file).Split(' ', StringSplitOptions.TrimEntries) is [var word, var seconds, ..]
                && long.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var unix))
            {
                at = DateTimeOffset.FromUnixTimeSeconds(unix);
                state = word switch
                {
                    "running" => now - at > LongestRun ? OsUpdateState.Failed : OsUpdateState.Running,
                    "done" => OsUpdateState.Done,
                    "failed" => OsUpdateState.Failed,
                    _ => OsUpdateState.Idle,
                };
            }
            if (File.Exists(Path.Combine(requestPath!, "request")) && state != OsUpdateState.Running) state = OsUpdateState.Requested;
            var log = Path.Combine(statusPath!, "log.txt");
            return new(state, at, File.Exists(log) ? string.Join('\n', File.ReadLines(log).TakeLast(LogLines)) : null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(OsUpdateState.Idle, Log: e.Message);
        }
    }

    /// <summary>False when the service is not set up, an update is already waiting or running, or the folder cannot be written.</summary>
    public static bool Request(string? requestPath, string? statusPath, string admin)
    {
        var current = Read(requestPath, statusPath, DateTimeOffset.UtcNow);
        if (current.State == OsUpdateState.NotSetUp || current.Busy) return false;
        try
        {
            using var file = new FileStream(Path.Combine(requestPath!, "request"), FileMode.CreateNew);
            using var writer = new StreamWriter(file);
            writer.WriteLine($"{admin} {DateTimeOffset.Now:O}");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
