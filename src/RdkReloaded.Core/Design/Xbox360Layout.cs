namespace RdkReloaded.Design;

/// <summary>Integer-pixel rectangles so a native renderer can avoid per-frame layout allocations.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
}

/// <summary>
/// Renderer-neutral dashboard geometry. The reference layout protects a 5% overscan-safe region at 1280×720,
/// keeps four 240×320 tiles visible, and leaves space for a 448-pixel Guide panel.
/// </summary>
public readonly record struct Xbox360DashboardLayout(
    int Width,
    int Height,
    PixelRect SafeArea,
    PixelRect Navigation,
    PixelRect Content,
    PixelRect GuidePanel,
    PixelRect Footer,
    int TileWidth,
    int TileHeight,
    int TileGap,
    int VisibleColumns,
    int VisibleRows)
{
    public int VisibleTileCapacity => VisibleColumns * VisibleRows;

    public PixelRect TileAt(int index)
    {
        if (index < 0 || index >= VisibleTileCapacity) throw new ArgumentOutOfRangeException(nameof(index));
        var column = index % VisibleColumns;
        var row = index / VisibleColumns;
        return new PixelRect(Content.X + column * (TileWidth + TileGap), Content.Y + row * (TileHeight + TileGap), TileWidth, TileHeight);
    }
}

/// <summary>720p-safe geometry for the dedicated RDK Reloaded installer. All dimensions are immutable integer pixels.</summary>
public readonly record struct Xbox360InstallerLayout(
    int Width,
    int Height,
    PixelRect SafeArea,
    PixelRect Brand,
    PixelRect MainPanel,
    PixelRect ProgressTrack,
    PixelRect SetupOptions,
    PixelRect Footer);

/// <summary>Safe 720p panels for read-only system information and storage browsing.</summary>
public readonly record struct Xbox360SystemStorageLayout(
    PixelRect SafeArea,
    PixelRect Header,
    PixelRect SystemPanel,
    PixelRect StoragePanel,
    PixelRect Footer,
    int VisibleRows);

public readonly record struct Xbox360TileViewport(int FirstVisibleIndex, int FocusedIndex, int VisibleCapacity)
{
    public static Xbox360TileViewport Create(int itemCount, int focusedIndex, int visibleCapacity)
    {
        if (itemCount <= 0) return new Xbox360TileViewport(0, 0, Math.Max(1, visibleCapacity));
        var capacity = Math.Max(1, visibleCapacity);
        var focus = Math.Clamp(focusedIndex, 0, itemCount - 1);
        var first = Math.Max(0, focus - capacity + 1);
        first = Math.Min(first, Math.Max(0, itemCount - capacity));
        return new Xbox360TileViewport(first, focus, capacity);
    }
}

public static class Xbox360Layout
{
    public const int ReferenceWidth = 1280;
    public const int ReferenceHeight = 720;
    public const int SafeMarginX = 64;
    public const int SafeMarginY = 36;
    public const int ReferenceGuideWidth = 448;

    public static Xbox360DashboardLayout Create(int width = ReferenceWidth, int height = ReferenceHeight)
    {
        if (width < 640 || height < 360) throw new ArgumentOutOfRangeException(nameof(width), "The dashboard requires at least a 640×360 render target.");
        var scaleX = width / (double)ReferenceWidth;
        var scaleY = height / (double)ReferenceHeight;
        var marginX = Math.Max(16, Scale(SafeMarginX, scaleX));
        var marginY = Math.Max(12, Scale(SafeMarginY, scaleY));
        var safe = new PixelRect(marginX, marginY, width - marginX * 2, height - marginY * 2);
        var navigationHeight = Math.Max(32, Scale(56, scaleY));
        var footerHeight = Math.Max(28, Scale(42, scaleY));
        var content = new PixelRect(safe.X, safe.Y + navigationHeight + Scale(20, scaleY), safe.Width, safe.Height - navigationHeight - footerHeight - Scale(32, scaleY));
        var tileWidth = Math.Max(120, Scale(DesignTokens.TileWidth, scaleX));
        var tileHeight = Math.Max(160, Scale(DesignTokens.TileHeight, scaleY));
        var tileGap = Math.Max(6, Scale(DesignTokens.TileGap, Math.Min(scaleX, scaleY)));
        var columns = Math.Max(1, Math.Min(4, (content.Width + tileGap) / (tileWidth + tileGap)));
        var rows = Math.Max(1, Math.Min(2, (content.Height + tileGap) / (tileHeight + tileGap)));
        var guideWidth = Math.Min(safe.Width, Math.Max(240, Scale(ReferenceGuideWidth, scaleX)));
        return new Xbox360DashboardLayout(
            width,
            height,
            safe,
            new PixelRect(safe.X, safe.Y, safe.Width, navigationHeight),
            content,
            new PixelRect(safe.Right - guideWidth, safe.Y, guideWidth, safe.Height),
            new PixelRect(safe.X, safe.Bottom - footerHeight, safe.Width, footerHeight),
            tileWidth,
            tileHeight,
            tileGap,
            columns,
            rows);
    }

    public static Xbox360InstallerLayout CreateInstaller(int width = ReferenceWidth, int height = ReferenceHeight)
    {
        var dashboard = Create(width, height);
        var safe = dashboard.SafeArea;
        var scaleX = width / (double)ReferenceWidth;
        var scaleY = height / (double)ReferenceHeight;
        var brandHeight = Math.Max(48, Scale(84, scaleY));
        var footerHeight = Math.Max(28, Scale(42, scaleY));
        var panelY = safe.Y + brandHeight + Math.Max(12, Scale(16, scaleY));
        var panelHeight = safe.Height - brandHeight - footerHeight - Math.Max(36, Scale(52, scaleY));
        var panel = new PixelRect(safe.X, panelY, safe.Width, panelHeight);
        var progressWidth = Math.Min(panel.Width, Math.Max(320, Scale(704, scaleX)));
        var progressHeight = Math.Max(12, Scale(18, scaleY));
        var progress = new PixelRect(panel.X + (panel.Width - progressWidth) / 2, panel.Y + panel.Height / 2, progressWidth, progressHeight);
        var optionHeight = Math.Max(44, Scale(58, scaleY));
        return new Xbox360InstallerLayout(
            width,
            height,
            safe,
            new PixelRect(safe.X, safe.Y, safe.Width, brandHeight),
            panel,
            progress,
            new PixelRect(panel.X + (panel.Width - progressWidth) / 2, progress.Y - optionHeight * 2, progressWidth, optionHeight * 3),
            new PixelRect(safe.X, safe.Bottom - footerHeight, safe.Width, footerHeight));
    }

    public static Xbox360SystemStorageLayout CreateSystemStorage(int width = ReferenceWidth, int height = ReferenceHeight)
    {
        var dashboard = Create(width, height);
        var safe = dashboard.SafeArea;
        var headerHeight = dashboard.Navigation.Height;
        var footerHeight = dashboard.Footer.Height;
        var gap = Math.Max(8, Scale(DesignTokens.SpacingLg, width / (double)ReferenceWidth));
        var panelY = safe.Y + headerHeight + gap;
        var panelHeight = safe.Height - headerHeight - footerHeight - gap * 2;
        var leftWidth = (safe.Width - gap) / 2;
        return new Xbox360SystemStorageLayout(
            safe,
            new PixelRect(safe.X, safe.Y, safe.Width, headerHeight),
            new PixelRect(safe.X, panelY, leftWidth, panelHeight),
            new PixelRect(safe.X + leftWidth + gap, panelY, safe.Width - leftWidth - gap, panelHeight),
            dashboard.Footer,
            Math.Max(1, Math.Min(10, panelHeight / Math.Max(32, Scale(46, height / (double)ReferenceHeight)))));
    }

    private static int Scale(int value, double scale) => (int)Math.Round(value * scale, MidpointRounding.AwayFromZero);
}
