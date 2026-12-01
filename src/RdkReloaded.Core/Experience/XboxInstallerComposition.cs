using RdkReloaded.Design;

namespace RdkReloaded.Experience;

/// <summary>Original installer composition using only primitive renderer commands shared with the dashboard.</summary>
public static class XboxInstallerComposer
{
    private static readonly Xbox360Color Background = Xbox360Color.FromHex(DesignTokens.Background);
    private static readonly Xbox360Color Panel = Xbox360Color.FromHex(DesignTokens.Surface);
    private static readonly Xbox360Color SetupBlue = Xbox360Color.FromHex(DesignTokens.SetupBlue);
    private static readonly Xbox360Color TextPrimary = Xbox360Color.FromHex(DesignTokens.TextPrimary);
    private static readonly Xbox360Color TextMuted = Xbox360Color.FromHex(DesignTokens.TextMuted);
    private static readonly Xbox360Color Accent = Xbox360Color.FromHex(DesignTokens.Accent);

    public static IReadOnlyList<Xbox360DrawCommand> Compose(XboxInstallerProjection projection)
    {
        var layout = projection.Layout;
        var commands = new List<Xbox360DrawCommand>(18)
        {
            new(Xbox360DrawKind.Clear, new PixelRect(0, 0, layout.Width, layout.Height), Background, Role: "installer-clear"),
            new(Xbox360DrawKind.FillRect, layout.MainPanel, projection.Surface == XboxInstallerSurface.Setup ? SetupBlue : Panel, Role: "installer-surface"),
            new(Xbox360DrawKind.Text, layout.Brand, TextPrimary, "RDK RELOADED", DesignTokens.TitleSizeSp, "installer-brand"),
            new(Xbox360DrawKind.Text, Inset(layout.MainPanel, 28), TextMuted, projection.Status, DesignTokens.SubtitleSizeSp, "installer-status")
        };
        if (projection.ShowsSetupOptions) ComposeSetup(projection, commands);
        if (projection.ShowsProgress)
        {
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, projection.Layout.ProgressTrack, Xbox360Color.FromHex(DesignTokens.SurfaceRaised), Role: "installer-progress-track"));
            var filled = new PixelRect(projection.Layout.ProgressTrack.X, projection.Layout.ProgressTrack.Y,
                projection.Layout.ProgressTrack.Width * projection.ProgressPercent / 100, projection.Layout.ProgressTrack.Height);
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, filled, Accent, Role: "installer-progress-fill"));
        }
        return commands;
    }

    private static void ComposeSetup(XboxInstallerProjection projection, List<Xbox360DrawCommand> commands)
    {
        var labels = new[] { "INSTALL", "EXIT", "ABOUT" };
        var rowHeight = projection.Layout.SetupOptions.Height / XboxInstallerPresentation.SetupOptionCount;
        for (var index = 0; index < labels.Length; index++)
        {
            var row = new PixelRect(projection.Layout.SetupOptions.X, projection.Layout.SetupOptions.Y + rowHeight * index,
                projection.Layout.SetupOptions.Width, rowHeight - 4);
            var focused = index == projection.FocusedSetupOptionIndex;
            if (focused) commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, row, Accent, Role: "installer-focus-ring"));
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, Inset(row, 12), focused ? Accent : TextPrimary, labels[index], DesignTokens.BodySizeSp, "installer-option"));
        }
    }

    private static PixelRect Inset(PixelRect rect, int amount) => new(rect.X + amount, rect.Y + amount, Math.Max(0, rect.Width - amount * 2), Math.Max(0, rect.Height - amount * 2));
}
