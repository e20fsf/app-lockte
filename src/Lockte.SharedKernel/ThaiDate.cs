using System.Globalization;

namespace Lockte.SharedKernel;

/// <summary>วันที่แบบ พ.ศ. as screens and messages show it: <c>d/M/yyyy</c> in the Thai Buddhist calendar (ADR 0002).</summary>
public static class ThaiDate
{
    public const string Pattern = "d/M/yyyy";

    /// <summary>th-TH: Buddhist years, Thai day and month names. Also the culture of date pickers.</summary>
    public static CultureInfo Culture { get; } = CultureInfo.ReadOnly(new CultureInfo("th-TH"));

    public static string Format(DateOnly date) => date.ToString(Pattern, Culture);

    /// <summary>
    /// A date typed in a box: <c>วัน/เดือน/ปี พ.ศ.</c> with the year in 4 digits (<c>1/10/2569</c>) or, as the Access forms took it, in 2 digits (<c>1/10/69</c> = 2569 —
    /// แก้ไขวัตถุดิบครั้งที่ 3). <c>-</c> and <c>.</c> separate as well as <c>/</c>. Anything else, or a day that does not exist, is null.
    /// </summary>
    public static DateOnly? Parse(string? text)
    {
        var parts = (text ?? "").Trim().Split(['/', '-', '.'], StringSplitOptions.TrimEntries);
        if (parts.Length != 3 || parts.Any(p => p.Length == 0 || !p.All(char.IsAsciiDigit))) return null;
        if (!int.TryParse(parts[0], out var day) || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var year)) return null;
        year = parts[2].Length switch { <= 2 => 2500 + year, 4 => year, _ => -1 };
        if (year < 2400 || year > 2700) return null;
        var gregorian = year - 543;
        return month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(gregorian, month) ? new DateOnly(gregorian, month, day) : null;
    }
}
