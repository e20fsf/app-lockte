using System.Globalization;
using System.Text.RegularExpressions;

namespace Lockte.Migration;

/// <summary>
/// แก้ไขเว็ป6 (20/12/2569): the recovered report definitions lost the ± of "51.0 ± 0.2 mm. / 50.80-51.20 mm." (only "51.0     0.2") and keep the
/// +0.3 / −0.5 of "76.0 +0.3/−0.5 mm." as little labels of their own beside the point. Both go back into the standard — only when the range printed
/// after "/" agrees with them (nominal ± tolerance = the two ends), so nothing is guessed: what does not agree stays as it was read.
/// </summary>
public static partial class QaTolerance
{
    private const string Number = @"\d+(?:\.\d+)?";

    // "     51.0     0.2  mm.  /  50.80-51.20  mm." or "3.50 mm.    0.15 mm./3.35-3.65 mm."
    [GeneratedRegex(@"^(?<lead>\s*)(?<nom>" + Number + @")(?<unit>\s*mm\.)?(?<gap>\s+)(?<tol>" + Number + @")(?<mid>\s*mm\.\s*/\s*)(?<lo>" + Number + @")\s*-\s*(?<hi>" + Number + @")(?<tail>.*)$")]
    private static partial Regex Symmetric();

    // "     76.0          mm.  /  75.50-76.30  mm." with "+0.3" and "-0.5" beside it
    [GeneratedRegex(@"^(?<lead>\s*)(?<nom>" + Number + @")(?<gap>\s+)(?<mid>mm\.\s*/\s*)(?<lo>" + Number + @")\s*-\s*(?<hi>" + Number + @")(?<tail>.*)$")]
    private static partial Regex Blank();

    /// <summary>The standard with its ± or +x/−y put back, and whether the labels beside it (<paramref name="beside"/>) were taken into it.</summary>
    public static (string? Standard, bool TookBeside) Restore(string? standard, IReadOnlyList<string> beside)
    {
        if (string.IsNullOrEmpty(standard)) return (standard, false);

        var plus = beside.Select(b => b.Replace(" ", "")).Where(b => b.StartsWith('+')).ToList();
        var minus = beside.Select(b => b.Replace(" ", "")).Where(b => b.StartsWith('-')).ToList();
        var blank = Blank().Match(standard);
        if (blank.Success && plus.Count == 1 && minus.Count == 1 && plus.Count + minus.Count == beside.Count)
        {
            var nom = Parse(blank.Groups["nom"].Value);
            var up = Parse(plus[0][1..]);
            var down = Parse(minus[0][1..]);
            if (nom + up == Parse(blank.Groups["hi"].Value) && nom - down == Parse(blank.Groups["lo"].Value))
                return ($"{blank.Groups["lead"].Value}{blank.Groups["nom"].Value}  {plus[0]}/{minus[0]}  {blank.Groups["mid"].Value}{blank.Groups["lo"].Value}-{blank.Groups["hi"].Value}{blank.Groups["tail"].Value}", true);
        }

        var symmetric = Symmetric().Match(standard);
        if (symmetric.Success)
        {
            var nom = Parse(symmetric.Groups["nom"].Value);
            var tol = Parse(symmetric.Groups["tol"].Value);
            if (tol > 0 && nom - tol == Parse(symmetric.Groups["lo"].Value) && nom + tol == Parse(symmetric.Groups["hi"].Value))
                return ($"{symmetric.Groups["lead"].Value}{symmetric.Groups["nom"].Value}{symmetric.Groups["unit"].Value}  ± {symmetric.Groups["tol"].Value}{symmetric.Groups["mid"].Value}{symmetric.Groups["lo"].Value}-{symmetric.Groups["hi"].Value}{symmetric.Groups["tail"].Value}", false);
        }
        return (standard, false);
    }

    private static decimal Parse(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);
}
