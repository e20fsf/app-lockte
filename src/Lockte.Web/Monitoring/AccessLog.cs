using System.Text;
using System.Text.Json;

namespace Lockte.Web.Monitoring;

public sealed record AccessCount(string Key, int Requests, int Errors);

/// <summary>What Caddy's access log says about the last <see cref="Window"/>: every request that reached the server.</summary>
public sealed record AccessSummary(
    TimeSpan Window, int Requests, int Status2xx, int Status3xx, int Status4xx, int Status5xx,
    IReadOnlyList<AccessCount> TopClients, IReadOnlyList<AccessCount> TopErrorPaths, DateTimeOffset? Oldest, bool Truncated)
{
    public static readonly AccessSummary Empty = new(TimeSpan.Zero, 0, 0, 0, 0, 0, [], [], null, false);
}

/// <summary>
/// Reads Caddy's JSON access log (<c>log { output file … format json }</c>, the proxy's log volume mounted read-only). Only the
/// last <see cref="MaxBytes"/> of the file are read, so a busy day may be cut short (<see cref="AccessSummary.Truncated"/>).
/// </summary>
public static class AccessLog
{
    public const int MaxBytes = 16 * 1024 * 1024;

    public static async Task<AccessSummary?> ReadAsync(string? path, TimeSpan window, DateTimeOffset now, CancellationToken cancel)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var truncated = file.Length > MaxBytes;
        if (truncated) file.Seek(-MaxBytes, SeekOrigin.End);
        using var reader = new StreamReader(file, Encoding.UTF8);
        if (truncated) await reader.ReadLineAsync(cancel); // a partial line
        var lines = new List<string>();
        while (await reader.ReadLineAsync(cancel) is { } line) lines.Add(line);
        return Summarize(lines, window, now, truncated);
    }

    public static AccessSummary Summarize(IEnumerable<string> lines, TimeSpan window, DateTimeOffset now, bool truncated = false)
    {
        var since = now - window;
        int total = 0, s2 = 0, s3 = 0, s4 = 0, s5 = 0;
        DateTimeOffset? oldest = null;
        var clients = new Dictionary<string, (int Requests, int Errors)>();
        var errorPaths = new Dictionary<string, (int Requests, int Errors)>();
        foreach (var line in lines)
        {
            if (!TryParse(line, out var at, out var ip, out var path, out var status) || at < since) continue;
            oldest ??= at;
            total++;
            switch (status / 100)
            {
                case 2: s2++; break;
                case 3: s3++; break;
                case 4: s4++; break;
                case 5: s5++; break;
            }
            var error = status >= 400;
            var c = clients.GetValueOrDefault(ip);
            clients[ip] = (c.Requests + 1, c.Errors + (error ? 1 : 0));
            if (error)
            {
                var key = $"{status} {path}";
                var e = errorPaths.GetValueOrDefault(key);
                errorPaths[key] = (e.Requests + 1, e.Errors + 1);
            }
        }
        static List<AccessCount> Top(Dictionary<string, (int Requests, int Errors)> d, int n)
            => d.OrderByDescending(x => x.Value.Requests).ThenBy(x => x.Key, StringComparer.Ordinal).Take(n)
                .Select(x => new AccessCount(x.Key, x.Value.Requests, x.Value.Errors)).ToList();
        return new(window, total, s2, s3, s4, s5, Top(clients, 10), Top(errorPaths, 10), oldest, truncated);
    }

    private static bool TryParse(string line, out DateTimeOffset at, out string ip, out string path, out int status)
    {
        at = default; ip = ""; path = ""; status = 0;
        if (line.Length == 0 || line[0] != '{') return false;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (!root.TryGetProperty("ts", out var ts) || !root.TryGetProperty("status", out var st) || !root.TryGetProperty("request", out var request))
                return false;
            at = ts.ValueKind == JsonValueKind.Number
                ? DateTimeOffset.FromUnixTimeMilliseconds((long)(ts.GetDouble() * 1000))
                : DateTimeOffset.Parse(ts.GetString()!);
            status = st.GetInt32();
            ip = request.TryGetProperty("client_ip", out var client) && client.GetString() is { Length: > 0 } c ? c
                : request.TryGetProperty("remote_ip", out var remote) ? remote.GetString() ?? "" : "";
            var uri = request.TryGetProperty("uri", out var u) ? u.GetString() ?? "" : "";
            var q = uri.IndexOf('?');
            path = q >= 0 ? uri[..q] : uri;
            if (path.Length > 120) path = path[..120];
            return true;
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException) { return false; }
    }
}
