using MudBlazor;

namespace Lockte.Web.Components.Layout;

/// <summary>The colours that differ between themes. Everything else (fonts, sizes, status colours) is the same in all of them.</summary>
public sealed record ThemeColors(
    string Primary, string PrimaryDark, string PrimaryTint, string Ink, string Background, string Line, string HeadLine,
    string Head, string HeadText, string Bar, string BarText, string BarLine, string BarHover, string BarHoverText, string LogoBackground,
    string HoverLine, string OutlineLine);

/// <summary>
/// One theme on offer: MudBlazor takes <see cref="Theme"/>, wwwroot/app.css takes the <c>--lk-*</c> variables of
/// <see cref="Css"/>, which override the classic values written there.
/// </summary>
public sealed class ThemeChoice(string key, string name, ThemeColors colors)
{
    public string Key { get; } = key;
    public string Name { get; } = name;
    public ThemeColors Colors { get; } = colors;
    public MudTheme Theme { get; } = LockteTheme.Build(colors);

    public string Css { get; } =
        $":root{{--lk-primary:{colors.Primary};--lk-primary-dark:{colors.PrimaryDark};--lk-primary-tint:{colors.PrimaryTint};" +
        $"--lk-ink:{colors.Ink};--lk-bg:{colors.Background};--lk-line:{colors.Line};--lk-head-line:{colors.HeadLine};" +
        $"--lk-head:{colors.Head};--lk-head-text:{colors.HeadText};--lk-bar-text:{colors.BarText};--lk-bar-line:{colors.BarLine};" +
        $"--lk-bar-hover:{colors.BarHover};--lk-bar-hover-text:{colors.BarHoverText};--lk-logo-bg:{colors.LogoBackground};" +
        $"--lk-hover-line:{colors.HoverLine};--lk-outline-line:{colors.OutlineLine}}}";
}

/// <summary>
/// The looks of the app (all light), one chosen per user. The classic one is the default: red from the company logo only where
/// white text sits on it (#C62828: 5.6:1 on white — the logo's own #FF0000 is 4:1 and fails WCAG AA for text), the rest slate grey.
/// In every theme text colours are at least 4.5:1 on their background and input borders at least 3:1.
/// </summary>
public static class LockteTheme
{
    public static readonly string[] FontFamily = ["Sarabun", "Leelawadee UI", "Tahoma", "sans-serif"];

    /// <summary>The theme last used on this PC, for the pages before sign-in (also written by wwwroot/js/theme-pick.js).</summary>
    public const string Cookie = "lk-theme";

    /// <summary>The choices in the order of the select box; the first is the default.</summary>
    public static readonly IReadOnlyList<ThemeChoice> Choices =
    [
        new("classic", "ขาว เส้นแดง", new(
            "#C62828", "#9F1D1D", "#FDF2F2", "#1F2933", "#F6F7F9", "#E4E7EB", "#D5DAE0",
            "#F1F3F6", "#1F2933", "#FFFFFF", "#1F2933", "#C62828", "#FDF2F2", "#9F1D1D", "transparent",
            "#E3A9A9", "#D9A0A0")),
        new("navy", "กรมท่า เน้นแดง", new(
            "#1E3556", "#142540", "#E8EEF7", "#1B2638", "#F3F5F9", "#DCE2EC", "#C9D2E0",
            "#2C4770", "#FFFFFF", "#1E3556", "#FFFFFF", "#D32F2F", "#35507A", "#FFFFFF", "#FFFFFF",
            "#9FB3D1", "#9FB3D1")),
        new("red", "แดงโลโก้", new(
            "#B71C1C", "#8E1414", "#FBE9E7", "#2B2323", "#FAF8F7", "#EBDFDD", "#DFCBC8",
            "#F7E4E1", "#6D1010", "#B71C1C", "#FFFFFF", "#7F1010", "#8E1414", "#FFFFFF", "#FFFFFF",
            "#E3A9A9", "#D9A0A0")),
        new("teal", "เขียวน้ำทะเล", new(
            "#0F6E6A", "#0B4F4C", "#E0F2F0", "#14302F", "#F2F7F6", "#D5E5E3", "#BFD8D5",
            "#D5ECE9", "#0B4340", "#0F5E5C", "#FFFFFF", "#2BA39B", "#0B4F4C", "#FFFFFF", "#FFFFFF",
            "#8CC7C2", "#8CC7C2")),
    ];

    /// <summary>The choice with <paramref name="key"/>; the default for none or one no longer offered.</summary>
    public static ThemeChoice Of(string? key) => Choices.FirstOrDefault(c => c.Key == key) ?? Choices[0];

    public static MudTheme Build(ThemeColors c) => new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = c.Primary,
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#455A64",
            SecondaryContrastText = "#FFFFFF",
            Info = "#01579B",
            Success = "#2E7D32",
            Warning = "#8A5100",
            Error = "#B71C1C",
            Background = c.Background,
            Surface = "#FFFFFF",
            AppbarBackground = c.Bar,
            AppbarText = c.BarText,
            DrawerBackground = "#FFFFFF",
            TextPrimary = c.Ink,
            TextSecondary = "#52606D",
            TextDisabled = "#8B95A1",
            ActionDefault = "#52606D",
            ActionDisabled = "#B0B8C1",
            ActionDisabledBackground = "#E4E7EB",
            Divider = c.Line,
            DividerLight = "#EEF0F3",
            TableLines = c.Line,
            TableStriped = "#F8F9FA",
            TableHover = c.PrimaryTint,
            LinesDefault = c.Line,
            LinesInputs = "#7B8794",
            OverlayDark = "rgba(31,41,51,0.5)",
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "8px", AppbarHeight = "64px" },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = FontFamily, FontSize = "1rem", LineHeight = "1.6" },
            H1 = new H1Typography { FontFamily = FontFamily, FontSize = "1.75rem", FontWeight = "700", LineHeight = "1.35", LetterSpacing = "0" },
            H2 = new H2Typography { FontFamily = FontFamily, FontSize = "1.5rem", FontWeight = "700", LineHeight = "1.35", LetterSpacing = "0" },
            H3 = new H3Typography { FontFamily = FontFamily, FontSize = "1.3rem", FontWeight = "700", LineHeight = "1.4", LetterSpacing = "0" },
            H4 = new H4Typography { FontFamily = FontFamily, FontSize = "1.2rem", FontWeight = "700", LineHeight = "1.4", LetterSpacing = "0" },
            H5 = new H5Typography { FontFamily = FontFamily, FontSize = "1.1rem", FontWeight = "700", LineHeight = "1.45", LetterSpacing = "0" },
            H6 = new H6Typography { FontFamily = FontFamily, FontSize = "1.05rem", FontWeight = "700", LineHeight = "1.5", LetterSpacing = "0" },
            Subtitle1 = new Subtitle1Typography { FontFamily = FontFamily, FontSize = "1.05rem", FontWeight = "500", LineHeight = "1.55", LetterSpacing = "0" },
            Subtitle2 = new Subtitle2Typography { FontFamily = FontFamily, FontSize = "1rem", FontWeight = "500", LineHeight = "1.55", LetterSpacing = "0" },
            Body1 = new Body1Typography { FontFamily = FontFamily, FontSize = "1.0625rem", FontWeight = "400", LineHeight = "1.6", LetterSpacing = "0" },
            Body2 = new Body2Typography { FontFamily = FontFamily, FontSize = "1rem", FontWeight = "400", LineHeight = "1.6", LetterSpacing = "0" },
            Button = new ButtonTypography { FontFamily = FontFamily, FontSize = "1rem", FontWeight = "500", LineHeight = "1.5", LetterSpacing = "0", TextTransform = "none" },
            Caption = new CaptionTypography { FontFamily = FontFamily, FontSize = ".9rem", FontWeight = "400", LineHeight = "1.5", LetterSpacing = "0" },
            Overline = new OverlineTypography { FontFamily = FontFamily, FontSize = ".85rem", FontWeight = "500", LineHeight = "1.5", LetterSpacing = "0", TextTransform = "none" },
        },
    };
}
