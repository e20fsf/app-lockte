namespace Lockte.Web.Reports.Purch;

/// <summary>
/// The point size that keeps a letterhead line (<see cref="PurchLetterheadOptions"/>) on one line of an HTML page: the forms squeeze it with <c>data-fit</c>, an HTML
/// page cannot, so the width is estimated from TH Sarabun New's advance widths (generously, so the line is never wider than estimated) and the size lowered to fit.
/// </summary>
public static class LetterheadFit
{
    /// <summary>Advance width in em: Thai marks above/below take none; the rest from TH Sarabun New, rounded up.</summary>
    public static double WidthEm(string text) => text.Sum(c => c switch
    {
        'ั' or (>= 'ิ' and <= 'ฺ') or (>= '็' and <= '๎') => 0.0,
        >= 'ก' and <= '๛' => 0.45,
        >= 'A' and <= 'Z' => 0.52,
        ' ' => 0.22,
        '.' or ',' or ':' or ';' or '(' or ')' or '-' => 0.27,
        _ => 0.42,
    });

    /// <summary>The largest size up to <paramref name="maxPt"/> at which <paramref name="text"/> fits in <paramref name="widthMm"/>.</summary>
    public static double FontPt(string? text, double widthMm, double maxPt = 11.9)
    {
        var em = string.IsNullOrEmpty(text) ? 0 : WidthEm(text);
        if (em <= 0) return maxPt;
        var fitPt = widthMm / 25.4 * 72 / em;
        return Math.Round(Math.Min(maxPt, fitPt), 1, MidpointRounding.ToZero);
    }
}
