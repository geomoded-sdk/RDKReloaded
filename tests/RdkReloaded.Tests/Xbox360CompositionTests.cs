using RdkReloaded.Design;
using RdkReloaded.Experience;

static class Xbox360CompositionTests
{
    public static (string Name, Func<Task> Execute)[] All =>
    [
        ("Xbox 360 composition stays inside the 720p target", CompositionFitsTarget),
        ("Xbox 360 composition opens a Guide panel with rows", CompositionGuidePanel),
        ("Xbox 360 composition highlights the focused tile with the accent", CompositionFocusAccent),
        ("Xbox 360 composition scales across safe render sizes", CompositionScales)
    ];

    static Task CompositionFitsTarget()
    {
        var dashboard = new Dashboard();
        var composition = Xbox360Composer.Compose(dashboard.Frame);
        Assert(composition.Commands.Count > 0, "composition produced no commands");
        Assert(!composition.GuideVisible, "guide should start closed");
        Assert(composition.Layout.Width == 1280 && composition.Layout.Height == 720, "reference target changed");
        Assert(composition.Viewport.FocusedIndex == dashboard.Frame.FocusIndex, "viewport lost focus");
        Assert(composition.VisibleTileCount <= composition.Layout.VisibleTileCapacity, "tile capacity exceeded");
        AssertWithin(composition);
        return Task.CompletedTask;
    }

    static Task CompositionGuidePanel()
    {
        var dashboard = new Dashboard();
        dashboard.Handle(InputButton.QuickMenu);
        var composition = Xbox360Composer.Compose(dashboard.Frame);
        Assert(composition.GuideVisible, "guide flag missing from composition");
        Assert(composition.Commands.Any(command => command.Role == "guide-panel"), "guide panel was not filled");
        Assert(composition.Commands.Any(command => command.Role == "guide-row-title"), "guide rows were not drawn");
        AssertWithin(composition);
        return Task.CompletedTask;
    }

    static Task CompositionFocusAccent()
    {
        var dashboard = new Dashboard();
        var composition = Xbox360Composer.Compose(dashboard.Frame);
        var accent = Xbox360Color.FromHex(DesignTokens.AccentFor(dashboard.Frame.AccentName));
        var focus = composition.Commands.First(command => command.Role == "tile-focus");
        Assert(focus.Color == accent, "focus tile did not use the accent color");
        Assert(focus.Rect == composition.Layout.TileAt(0), "focus tile did not map to the first slot");
        Assert(composition.Commands.Count(command => command.Role == "tile-focus") == 1, "more than one tile was focused");
        return Task.CompletedTask;
    }

    static Task CompositionScales()
    {
        var frame = new Dashboard().Frame;
        foreach (var (width, height) in new[] { (1280, 720), (1920, 1080), (640, 360) })
        {
            var composition = Xbox360Composer.Compose(frame, Xbox360Layout.Create(width, height));
            Assert(composition.Layout.Width == width && composition.Layout.Height == height, "layout did not honor the target size");
            AssertWithin(composition);
        }
        return Task.CompletedTask;
    }

    static void AssertWithin(Xbox360Composition composition)
    {
        foreach (var command in composition.Commands)
        {
            Assert(command.Rect.X >= 0 && command.Rect.Y >= 0, $"command '{command.Role}' starts outside the surface");
            Assert(command.Rect.Right <= composition.Layout.Width, $"command '{command.Role}' exceeds width");
            Assert(command.Rect.Bottom <= composition.Layout.Height, $"command '{command.Role}' exceeds height");
        }
    }

    static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
