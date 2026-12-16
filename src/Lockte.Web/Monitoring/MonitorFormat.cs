using System.Globalization;

namespace Lockte.Web.Monitoring;

/// <summary>How /admin/monitor writes numbers, sizes and times (Thai, พ.ศ.).</summary>
public static class MonitorFormat
{
    public static readonly CultureInfo Thai = CultureInfo.GetCultureInfo("th-TH");

    public static string Bytes(long bytes) => bytes switch
    {
        >= 1L << 40 => $"{bytes / (double)(1L << 40):0.0} TB",
        >= 1L << 30 => $"{bytes / (double)(1L << 30):0.0} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):0} MB",
        >= 1L << 10 => $"{bytes / (double)(1L << 10):0} KB",
        _ => $"{bytes} B",
    };

    public static string Bytes(long? bytes) => bytes is { } b ? Bytes(b) : "-";

    public static string PerSecond(double bytes) => bytes < 1024 ? $"{bytes:0} B/s" : Bytes((long)bytes) + "/s";

    public static string Number(long n) => n.ToString("N0", Thai);

    public static string When(DateTimeOffset? at) => at is { } a ? a.ToLocalTime().ToString("d MMM yyyy HH:mm", Thai) : "-";

    public static string Time(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm:ss", Thai);

    public static string Duration(TimeSpan? span) => span is not { } t ? "-"
        : t.TotalDays >= 1 ? $"{(int)t.TotalDays} วัน {t.Hours} ชั่วโมง"
        : t.TotalHours >= 1 ? $"{t.Hours} ชั่วโมง {t.Minutes} นาที"
        : t.TotalMinutes >= 1 ? $"{t.Minutes} นาที {t.Seconds} วินาที"
        : $"{t.TotalSeconds:0.0} วินาที";

    public static string Ago(DateTimeOffset? at, DateTimeOffset now)
    {
        if (at is not { } a) return "-";
        var span = now - a;
        return span.TotalDays >= 1 ? $"{(int)span.TotalDays} วันก่อน"
            : span.TotalHours >= 1 ? $"{(int)span.TotalHours} ชั่วโมงก่อน"
            : $"{Math.Max(0, (int)span.TotalMinutes)} นาทีก่อน";
    }

    public static string Ms(TimeSpan? span) => span is { } t ? t.TotalMilliseconds >= 1000 ? $"{t.TotalSeconds:0.0} วินาที" : $"{t.TotalMilliseconds:0} ms" : "-";

    /// <summary>pg_stat_activity states in Thai.</summary>
    public static string ConnectionState(string state) => state switch
    {
        "active" => "กำลังทำงาน",
        "idle" => "ว่าง (รอคำสั่ง)",
        "idle in transaction" => "ค้างใน transaction",
        "idle in transaction (aborted)" => "ค้างใน transaction ที่ผิดพลาด",
        "background" => "งานเบื้องหลังของ PostgreSQL",
        _ => state,
    };
}
