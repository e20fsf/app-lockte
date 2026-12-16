using System.Globalization;

namespace Lockte.Web.Monitoring;

/// <summary>
/// The language of /admin/monitor (Thai or English, the admin's choice, kept in the browser): the page's words and how it
/// writes times, sizes and durations. The rest of LOCKTE stays Thai; alerts sent out stay Thai.
/// </summary>
public sealed class MonitorText(bool english)
{
    public static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

    public bool En => english;
    public CultureInfo Culture => english ? English : MonitorFormat.Thai;

    /// <summary>The Thai or the English text.</summary>
    public string this[string thai, string en] => english ? en : thai;

    public string Bytes(long bytes) => MonitorFormat.Bytes(bytes);
    public string Bytes(long? bytes) => MonitorFormat.Bytes(bytes);
    public string PerSecond(double bytes) => MonitorFormat.PerSecond(bytes);
    public string Number(long n) => n.ToString("N0", Culture);

    public string When(DateTimeOffset? at) => at is { } a ? a.ToLocalTime().ToString("d MMM yyyy HH:mm", Culture) : "-";
    public string Time(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm:ss", Culture);
    public string Format(DateTimeOffset at, string format) => at.ToLocalTime().ToString(format, Culture);

    public string Duration(TimeSpan? span) => span is not { } t ? "-"
        : t.TotalDays >= 1 ? this[$"{(int)t.TotalDays} วัน {t.Hours} ชั่วโมง", $"{(int)t.TotalDays} d {t.Hours} h"]
        : t.TotalHours >= 1 ? this[$"{t.Hours} ชั่วโมง {t.Minutes} นาที", $"{t.Hours} h {t.Minutes} min"]
        : t.TotalMinutes >= 1 ? this[$"{t.Minutes} นาที {t.Seconds} วินาที", $"{t.Minutes} min {t.Seconds} s"]
        : this[$"{t.TotalSeconds:0.0} วินาที", $"{t.TotalSeconds:0.0} s"];

    public string Ago(DateTimeOffset? at, DateTimeOffset now)
    {
        if (at is not { } a) return "-";
        var span = now - a;
        return span.TotalDays >= 1 ? this[$"{(int)span.TotalDays} วันก่อน", $"{(int)span.TotalDays} d ago"]
            : span.TotalHours >= 1 ? this[$"{(int)span.TotalHours} ชั่วโมงก่อน", $"{(int)span.TotalHours} h ago"]
            : this[$"{Math.Max(0, (int)span.TotalMinutes)} นาทีก่อน", $"{Math.Max(0, (int)span.TotalMinutes)} min ago"];
    }

    public string Ms(TimeSpan? span) => span is { } t
        ? t.TotalMilliseconds >= 1000 ? this[$"{t.TotalSeconds:0.0} วินาที", $"{t.TotalSeconds:0.0} s"] : $"{t.TotalMilliseconds:0} ms"
        : "-";

    public string ConnectionState(string state) => english ? state switch
    {
        "active" => "running",
        "idle" => "idle",
        "idle in transaction" => "idle in transaction",
        "idle in transaction (aborted)" => "idle in aborted transaction",
        "background" => "PostgreSQL background work",
        _ => state,
    } : MonitorFormat.ConnectionState(state);
}
