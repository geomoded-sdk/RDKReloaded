namespace RdkReloaded.Design;

/// <summary>Renderer-independent design system values. Target adapters convert these to native colors and pixels.</summary>
public static class DesignTokens
{
    public const string Background = "#101112";
    public const string Surface = "#1A1D1E";
    public const string SurfaceRaised = "#252A2B";
    public const string HeroSurface = "#14191A";
    public const string HeroLine = "#2A3838";
    public const string Accent = "#107C10";
    public const string AccentBright = "#16A416";
    public const string SetupBlue = "#0D4F8B";
    public const string TextPrimary = "#F2F4F4";
    public const string TextMuted = "#AAB2B3";
    public const string TextDisabled = "#6B7374";
    public const string FocusRing = "#4CD44C";
    public const string GuideSurface = "#16191A";
    public const string GuidePanel = "#202526";
    public const string Scrim = "#CC000000";
    public const string Danger = "#D13438";
    public const string Warning = "#F2C661";
    public const string Success = "#4CD44C";

    public const int BaseSpacing = 8;
    public const int SpacingXs = 4;
    public const int SpacingSm = 8;
    public const int SpacingMd = 16;
    public const int SpacingLg = 24;
    public const int SpacingXl = 32;

    public const int CardCornerRadius = 8;
    public const int FocusStroke = 3;
    public const int TileWidth = 240;
    public const int TileHeight = 320;
    public const int TileGap = 12;

    public const int TitleSizeSp = 34;
    public const int SubtitleSizeSp = 20;
    public const int BodySizeSp = 16;
    public const int CaptionSizeSp = 13;

    public const int TransitionCadenceMilliseconds = 500;
    public const int MotionFastMilliseconds = 120;
    public const int MotionNormalMilliseconds = 240;
    public const int MotionSlowMilliseconds = 400;
    public const int GuideTransitionMilliseconds = 180;

    /// <summary>Named accent presets a presentation host may expose in Settings.</summary>
    public static readonly IReadOnlyList<string> AccentNames = ["green", "teal", "blue", "amber"];

    public static string AccentFor(string name) => name switch
    {
        "teal" => "#0E7C7B",
        "blue" => "#0D6EFD",
        "amber" => "#C98A00",
        _ => Accent
    };

    public static TimeSpan AnimationDuration(bool reducedMotion, TimeSpan normal) =>
        reducedMotion ? TimeSpan.FromMilliseconds(Math.Min(250, normal.TotalMilliseconds)) : normal;
}
