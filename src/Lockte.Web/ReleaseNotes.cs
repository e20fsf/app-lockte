using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Lockte.Web;

/// <summary>
/// The versions shown on หน้าประวัติโปรแกรม: CHANGELOG.md at the repo root, embedded in the app (Lockte.Web.csproj), newest first.
/// A release is a "## vX.Y.Z — d/M/yyyy" heading (Buddhist year, the line deploy/Build-Package.ps1 reads the number from),
/// then plain lines (a note about the release) and "- " lines (what changed). Anything above the first heading is for the file's editors.
/// The "## ก่อนปล่อยรุ่นแรก — range" (history before v1.0.0) and "## ภาพรวมระบบ" (what the program is, its technology) headings have no number;
/// they are only shown to the admin.
/// </summary>
public static partial class ReleaseNotes
{
    public sealed record Release(string Version, string Date, IReadOnlyList<string> Notes, IReadOnlyList<string> Changes, bool AdminOnly = false);

    private const string ResourceName = "Lockte.Web.CHANGELOG.md";

    private static readonly Lazy<IReadOnlyList<Release>> embedded = new(() =>
    {
        using var stream = typeof(ReleaseNotes).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"{ResourceName} is not embedded");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    });

    /// <summary>The releases of the CHANGELOG.md this app was built with, newest first.</summary>
    public static IReadOnlyList<Release> All => embedded.Value;

    public static IReadOnlyList<Release> Parse(string markdown)
    {
        var releases = new List<Release>();
        string? version = null, date = null;
        var early = false;
        List<string> notes = [], changes = [];

        void Close()
        {
            if (version is not null) releases.Add(new Release(version, date!, notes, changes, early));
            notes = [];
            changes = [];
        }

        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.Trim();
            var heading = Heading().Match(line);
            var before = AdminSection().Match(line);
            if (heading.Success || before.Success)
            {
                Close();
                early = before.Success;
                version = early ? before.Groups[1].Value : heading.Groups[1].Value;
                date = ThaiDate((early ? before : heading).Groups[2].Value);
            }
            else if (version is null || line.Length == 0) { }
            else if (line.StartsWith("- ")) changes.Add(line[2..].Trim());
            else notes.Add(line);
        }
        Close();
        return releases;
    }

    /// <summary>"12/12/2569" → "12 ธันวาคม 2569"; anything else is shown as it is.</summary>
    public static string ThaiDate(string text)
    {
        var parts = text.Split('/');
        if (parts.Length == 3 && int.TryParse(parts[0], out var day) && int.TryParse(parts[1], out var month) && month is >= 1 and <= 12
            && int.TryParse(parts[2], out var year))
            return $"{day} {CultureInfo.GetCultureInfo("th-TH").DateTimeFormat.MonthNames[month - 1]} {year}";
        return text;
    }

    /// <summary>The release number ("1.4.0") of what AppVersion shows, or null for a build that did not come from Build-Package.ps1.</summary>
    public static string? Running(AppVersion version)
    {
        var match = Number().Match(version.Text);
        return match.Success ? match.Value : null;
    }

    /// <summary>The <c>**bold**</c> of CHANGELOG.md as &lt;strong&gt;; everything else is encoded, so a line can never bring its own markup.</summary>
    public static MarkupString Bold(string line)
        => new(BoldMark().Replace(HtmlEncoder.Default.Encode(line), "<strong>$1</strong>"));

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex BoldMark();

    public const string BeforeFirstTitle = "ก่อนปล่อยรุ่นแรก";
    public const string OverviewTitle = "ภาพรวมระบบ";

    [GeneratedRegex(@"^## (ก่อนปล่อยรุ่นแรก|ภาพรวมระบบ)\s*(?:[—–-]\s*(.*))?$")]
    private static partial Regex AdminSection();

    [GeneratedRegex(@"^## v(\d+\.\d+\.\d+)\s*(?:[—–-]\s*(.*))?$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\d+\.\d+\.\d+")]
    private static partial Regex Number();
}
