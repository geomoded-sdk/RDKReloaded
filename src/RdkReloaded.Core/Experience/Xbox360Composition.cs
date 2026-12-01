using RdkReloaded.Design;

namespace RdkReloaded.Experience;

public enum Xbox360DrawKind { Clear, FillRect, Text }

/// <summary>8-bit RGBA color a native renderer can upload directly.</summary>
public readonly record struct Xbox360Color(byte R, byte G, byte B, byte A)
{
    public static Xbox360Color FromHex(string hex)
    {
        var value = hex.AsSpan().TrimStart('#');
        if (value.Length == 8)
            return new Xbox360Color(Hex(value[2..4]), Hex(value[4..6]), Hex(value[6..8]), Hex(value[..2]));
        if (value.Length == 6)
            return new Xbox360Color(Hex(value[..2]), Hex(value[2..4]), Hex(value[4..6]), 255);
        throw new FormatException($"Unsupported color '{hex}'.");
    }

    private static byte Hex(ReadOnlySpan<char> pair) => byte.Parse(pair, System.Globalization.NumberStyles.HexNumber);
}

/// <summary>One primitive draw call. The native adapter maps this onto IConsoleRenderer fill/text calls.</summary>
public sealed record Xbox360DrawCommand(
    Xbox360DrawKind Kind,
    PixelRect Rect,
    Xbox360Color Color,
    string? Text = null,
    int TextSizeSp = 0,
    string? Role = null);

public sealed record Xbox360Composition(
    Xbox360DashboardLayout Layout,
    Xbox360TileViewport Viewport,
    IReadOnlyList<Xbox360DrawCommand> Commands,
    int VisibleTileCount,
    bool GuideVisible,
    int TransitionDurationMilliseconds,
    bool ReducedMotion);

/// <summary>
/// Platform-neutral 720p composition for the native Xbox 360 renderer. It performs no I/O, no allocations of
/// textures, and emits only primitives the adapter already exposes (clear, fill rectangle, text). The native
/// presentation can mirror this ordering so PC previews and console frames stay consistent.
/// </summary>
public static class Xbox360Composer
{
    private static readonly Xbox360Color Background = Xbox360Color.FromHex(DesignTokens.Background);
    private static readonly Xbox360Color Surface = Xbox360Color.FromHex(DesignTokens.Surface);
    private static readonly Xbox360Color SurfaceRaised = Xbox360Color.FromHex(DesignTokens.SurfaceRaised);
    private static readonly Xbox360Color HeroSurface = Xbox360Color.FromHex(DesignTokens.HeroSurface);
    private static readonly Xbox360Color HeroLine = Xbox360Color.FromHex(DesignTokens.HeroLine);
    private static readonly Xbox360Color TextPrimary = Xbox360Color.FromHex(DesignTokens.TextPrimary);
    private static readonly Xbox360Color TextMuted = Xbox360Color.FromHex(DesignTokens.TextMuted);
    private static readonly Xbox360Color GuideSurface = Xbox360Color.FromHex(DesignTokens.GuideSurface);

    public static Xbox360Composition Compose(DashboardFrame frame, Xbox360DashboardLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var geometry = layout ?? Xbox360Layout.Create();
        var accent = Xbox360Color.FromHex(DesignTokens.AccentFor(frame.AccentName));
        var commands = new List<Xbox360DrawCommand>(52);

        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Clear, Full(geometry), Background, Role: "clear"));

        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, geometry.Navigation, Surface, Role: "navigation"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, Inset(geometry.Navigation, 12), TextPrimary,
            frame.SectionTitle.ToUpperInvariant(), DesignTokens.SubtitleSizeSp, "section-title"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, Inset(geometry.Navigation, 12), TextMuted,
            frame.SystemStatus, DesignTokens.CaptionSizeSp, "system-status"));

        var hero = HeroRect(geometry);
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, hero, HeroSurface, Role: "hero-surface"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, new PixelRect(hero.X, hero.Y, 4, hero.Height), accent, Role: "hero-accent"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, new PixelRect(hero.X + 4, hero.Bottom - 1, hero.Width - 4, 1), HeroLine, Role: "hero-divider"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, new PixelRect(hero.X + 24, hero.Y + 18, hero.Width - 48, 22), accent,
            "RDK RELOADED · HOME SHELL", DesignTokens.CaptionSizeSp, "hero-kicker"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, new PixelRect(hero.X + 24, hero.Y + 46, hero.Width - 48, 46), TextPrimary,
            frame.HeroTitle ?? "RDK Reloaded", DesignTokens.TitleSizeSp, "hero-title"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, new PixelRect(hero.X + 24, hero.Y + 94, hero.Width - 48, 30), TextMuted,
            frame.HeroSubtitle ?? "Independent Xbox 360 homebrew dashboard", DesignTokens.SubtitleSizeSp, "hero-subtitle"));

        var cards = frame.Cards;
        // The visual rail is intentionally one row: it keeps the hero dominant at both 720p and 1080p.
        var railCapacity = geometry.VisibleColumns;
        var viewport = Xbox360TileViewport.Create(cards.Count, frame.FocusIndex, railCapacity);
        var visible = Math.Min(Math.Max(0, cards.Count - viewport.FirstVisibleIndex), railCapacity);
        for (var slot = 0; slot < visible; slot++)
        {
            var cardIndex = viewport.FirstVisibleIndex + slot;
            var tile = RailTileAt(geometry, hero, slot);
            var focused = cardIndex == viewport.FocusedIndex;
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, tile, focused ? accent : Surface,
                Role: focused ? "tile-focus" : "tile"));

            var inner = Inset(tile, focused ? DesignTokens.FocusStroke : 1);
            if (focused)
                commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, tile, accent, Role: "focus-ring"));
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, inner, focused ? SurfaceRaised : Surface, Role: "tile-surface"));

            var text = Inset(inner, 10);
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, TopSlot(text, 0), TextPrimary,
                cards[cardIndex].Title, DesignTokens.BodySizeSp, "tile-title"));
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, TopSlot(text, 1), TextMuted,
                cards[cardIndex].Subtitle, DesignTokens.CaptionSizeSp, "tile-subtitle"));
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, BottomSlot(text, DesignTokens.CaptionSizeSp * 2), TextMuted,
                cards[cardIndex].State, DesignTokens.CaptionSizeSp, "tile-state"));
        }

        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, geometry.Footer, Surface, Role: "footer"));
        var footer = frame.Notice ?? $"{frame.ContentSource} • {frame.SectionSubtitle}";
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, Inset(geometry.Footer, 8), TextMuted,
            footer, DesignTokens.CaptionSizeSp, "footer-text"));

        if (frame.Guide.IsOpen)
            ComposeGuide(frame.Guide, geometry, accent, commands);

        return new Xbox360Composition(geometry, viewport, commands, visible, frame.Guide.IsOpen,
            frame.ReducedMotion ? 0 : DesignTokens.MotionNormalMilliseconds, frame.ReducedMotion);
    }

    private static void ComposeGuide(GuideFrame guide, Xbox360DashboardLayout geometry, Xbox360Color accent, List<Xbox360DrawCommand> commands)
    {
        var panel = geometry.GuidePanel;
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, new PixelRect(0, 0, panel.X, geometry.Height),
            Xbox360Color.FromHex(DesignTokens.Scrim), Role: "guide-scrim"));
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, panel, GuideSurface, Role: "guide-panel"));

        var header = new PixelRect(panel.X + 12, panel.Y + 10, panel.Width - 24, DesignTokens.SubtitleSizeSp + 12);
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, header, accent,
            $"GUIDE · {guide.Tab.ToString().ToUpperInvariant()}", DesignTokens.SubtitleSizeSp, "guide-header"));

        var rowHeight = DesignTokens.BodySizeSp * 3;
        var listTop = header.Bottom + 8;
        var available = Math.Max(1, (panel.Bottom - listTop - DesignTokens.CaptionSizeSp * 3) / rowHeight);
        var visible = Math.Min(guide.Entries.Count, available);
        for (var index = 0; index < visible; index++)
        {
            var entry = guide.Entries[index];
            var row = new PixelRect(panel.X + 8, listTop + index * rowHeight, panel.Width - 16, rowHeight - 6);
            var focused = index == guide.FocusIndex;
            if (focused) commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.FillRect, row, SurfaceRaised, Role: "guide-row-focus"));
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, Inset(row, 8), focused ? accent : TextPrimary,
                entry.Title, DesignTokens.BodySizeSp, "guide-row-title"));
            commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, Inset(row, 8), TextMuted,
                entry.Detail, DesignTokens.CaptionSizeSp, "guide-row-detail"));
        }

        var hint = new PixelRect(panel.X + 8, panel.Bottom - DesignTokens.CaptionSizeSp * 3, panel.Width - 16, DesignTokens.CaptionSizeSp * 2);
        commands.Add(new Xbox360DrawCommand(Xbox360DrawKind.Text, hint, TextMuted, guide.Hint, DesignTokens.CaptionSizeSp, "guide-hint"));
    }

    private static PixelRect Full(Xbox360DashboardLayout layout) => new(0, 0, layout.Width, layout.Height);

    private static PixelRect HeroRect(Xbox360DashboardLayout layout)
    {
        var height = Math.Min(140, Math.Max(96, layout.Content.Height / 3));
        return new PixelRect(layout.Content.X, layout.Content.Y, layout.Content.Width, height);
    }

    private static PixelRect RailTileAt(Xbox360DashboardLayout layout, PixelRect hero, int slot)
    {
        var baseTile = layout.TileAt(slot);
        var offset = Math.Min(32, Math.Max(8, layout.Content.Width / 36));
        return new PixelRect(baseTile.X + offset, hero.Bottom + 22 + baseTile.Y - layout.Content.Y, baseTile.Width, baseTile.Height);
    }

    private static PixelRect Inset(PixelRect rect, int amount) =>
        new(rect.X + amount, rect.Y + amount, Math.Max(0, rect.Width - amount * 2), Math.Max(0, rect.Height - amount * 2));

    private static PixelRect TopSlot(PixelRect rect, int line) =>
        new(rect.X, rect.Y + line * DesignTokens.CaptionSizeSp, rect.Width, Math.Min(rect.Height, DesignTokens.CaptionSizeSp * 2));

    private static PixelRect BottomSlot(PixelRect rect, int height) =>
        new(rect.X, rect.Bottom - Math.Min(rect.Height, height), rect.Width, Math.Min(rect.Height, height));
}
