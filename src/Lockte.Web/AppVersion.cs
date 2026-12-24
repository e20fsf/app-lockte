using System.Reflection;
using System.Text.RegularExpressions;

namespace Lockte.Web;

/// <summary>
/// The version of the deployed package (#453). deploy/Build-Package.ps1 passes the same string as version.txt —
/// X.Y.Z-yyyyMMdd-HHmm-ssfff, the number from CHANGELOG.md and when it was built — as the assembly's InformationalVersion,
/// and the page shows it as "X.Y.Z (yyyyMMdd-HHmmssfff)" (a leading "v", as older builds had, is dropped). A build that did not come from the script (dev PC, tests) has only the
/// SDK default (1.0.0, maybe +commit) and shows "dev". Anything else is shown as it is.
/// </summary>
public sealed partial class AppVersion(string? informationalVersion)
{
    public const string Dev = "dev";

    /// <summary>What the page shows: the package version, or "dev".</summary>
    public string Text { get; } = Normalize(informationalVersion);

    public static AppVersion FromAssembly(Assembly assembly) =>
        new(assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    public static string Normalize(string? informationalVersion)
    {
        var v = informationalVersion ?? "";
        var plus = v.IndexOf('+');
        if (plus >= 0) v = v[..plus]; // the SDK's +<source revision> suffix
        v = v.Trim();
        foreach (var suffix in new[] { "-app-only", "-dirty" }) // build flags of version.txt: not part of the number shown
            v = v.Replace(suffix, "");
        if (v.Length == 0 || v == "1.0.0") return Dev;
        var release = Release().Match(v);
        return release.Success ? $"{release.Groups[1].Value} ({release.Groups[2].Value}-{release.Groups[3].Value}{release.Groups[4].Value})" : v;
    }

    [GeneratedRegex(@"^v?(\d+\.\d+\.\d+)-(\d{8})-(\d{4})-(\d{5})$")]
    private static partial Regex Release();
}
