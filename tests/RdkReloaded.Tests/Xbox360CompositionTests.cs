using RdkReloaded.Design;
using RdkReloaded.Experience;

static class Xbox360CompositionTests
{
    public static (string Name, Func<Task> Execute)[] All =>
    [
        ("Xbox 360 composition stays inside the 720p target", CompositionFitsTarget),
        ("Xbox 360 composition opens a Guide panel with rows", CompositionGuidePanel),
        ("Xbox 360 composition highlights the focused tile with the accent", CompositionFocusAccent),
        ("Xbox 360 composition scales across safe render sizes", CompositionScales),
        ("Xbox 360 composition covers every dashboard section", CompositionCoversSections),
        ("Xbox 360 composition renders every Guide tab", CompositionCoversGuideTabs),
        ("Xbox 360 composition renders original hero rail and reduced-motion contract", CompositionHeroRailAndMotion),
        ("Xbox 360 installer composition uses setup blue and explicit focus", InstallerCompositionSetup),
        ("Xbox 360 UI header matches the reference layout", UiHeaderMatchesLayout)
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
        Assert(focus.Rect.X > composition.Layout.Content.X && focus.Rect.Y > composition.Layout.Content.Y,
            "focus tile did not map to the offset hero rail");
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

    static Task CompositionCoversSections()
    {
        var dashboard = new Dashboard();
        var titles = new HashSet<string>();
        foreach (var _ in Enum.GetValues<DashboardSection>())
        {
            var composition = Xbox360Composer.Compose(dashboard.Frame);
            var title = composition.Commands.Single(command => command.Role == "section-title");
            Assert(title.Text == dashboard.Frame.SectionTitle.ToUpperInvariant(), $"section title mismatch for {dashboard.Frame.Section}");
            Assert(composition.Commands.Any(command => command.Role is "tile" or "tile-focus"), $"no tile rendered for {dashboard.Frame.Section}");
            AssertWithin(composition);
            titles.Add(title.Text!);
            dashboard.Handle(InputButton.Right);
        }
        Assert(titles.Count == Enum.GetValues<DashboardSection>().Length, "sections did not produce distinct titles");
        return Task.CompletedTask;
    }

    static Task CompositionCoversGuideTabs()
    {
        var dashboard = new Dashboard();
        dashboard.Handle(InputButton.QuickMenu);
        var tabs = new HashSet<string>();
        foreach (var _ in Enum.GetValues<GuideTab>())
        {
            var composition = Xbox360Composer.Compose(dashboard.Frame);
            Assert(composition.GuideVisible, "guide should be open");
            var header = composition.Commands.Single(command => command.Role == "guide-header");
            Assert(header.Text == $"GUIDE \u00B7 {dashboard.Guide.Tab.ToString().ToUpperInvariant()}", $"guide header mismatch for {dashboard.Guide.Tab}");
            Assert(composition.Commands.Any(command => command.Role == "guide-row-title"), $"no guide row rendered for {dashboard.Guide.Tab}");
            AssertWithin(composition);
            tabs.Add(dashboard.Guide.Tab.ToString());
            dashboard.Handle(InputButton.Right);
        }
        Assert(tabs.Count == Enum.GetValues<GuideTab>().Length, "guide tabs did not cycle");
        return Task.CompletedTask;
    }

    static Task UiHeaderMatchesLayout()
    {
        var layout = Xbox360Layout.Create();
        var header = Xbox360UiData.ToCHeader(layout);
        Assert(header.Contains($"#define RDK_UI_WIDTH {layout.Width}"), "ui header width drifted");
        Assert(header.Contains($"#define RDK_UI_HEIGHT {layout.Height}"), "ui header height drifted");
        Assert(header.Contains($"#define RDK_UI_GUIDE_X {layout.GuidePanel.X}"), "ui header guide x drifted");
        Assert(header.Contains($"#define RDK_UI_TILE_COUNT {layout.VisibleTileCapacity}"), "ui header tile count drifted");
        Assert(header.Contains($"static const RdkUiRect RDK_UI_GUIDE_PANEL RDK_UI_UNUSED = {{ {layout.GuidePanel.X}, {layout.GuidePanel.Y}, {layout.GuidePanel.Width}, {layout.GuidePanel.Height} }};"), "ui header guide rect drifted");
        Assert(header.Contains("#define RDK_UI_UNUSED __attribute__((unused))"), "ui header lost the unused marker");
        for (var index = 0; index < layout.VisibleTileCapacity; index++)
        {
            var tile = layout.TileAt(index);
            Assert(header.Contains($"{{ {tile.X}, {tile.Y}, {tile.Width}, {tile.Height} }}"), $"ui header tile {index} drifted");
        }
        Assert(header.Contains("static const char *const RDK_UI_SECTIONS[]"), "ui header sections missing");
        Assert(header.Contains("\"SYSTEM INFORMATION\","), "ui header lost the system information label");
        Assert(header.Contains("static const char *const RDK_UI_GUIDE_TABS[]"), "ui header guide tabs missing");
        Assert(Xbox360UiData.ToCHeader(layout) == header, "ui header is not deterministic");
        return Task.CompletedTask;
    }

    static Task CompositionHeroRailAndMotion()
    {
        var dashboard = new Dashboard();
        var composition = Xbox360Composer.Compose(dashboard.Frame);
        Assert(composition.Commands.Any(command => command.Role == "hero-surface"), "hero surface missing");
        Assert(composition.Commands.Any(command => command.Role == "hero-title"), "hero typography missing");
        Assert(composition.Commands.Any(command => command.Role == "focus-ring"), "focus ring missing");
        var tile = composition.Commands.First(command => command.Role == "tile-focus");
        Assert(tile.Rect.X > composition.Layout.Content.X && tile.Rect.Y > composition.Layout.Content.Y, "tile rail was not offset beneath hero");
        for (var index = 0; index < 4; index++) dashboard.Handle(InputButton.Right);
        dashboard.Handle(InputButton.Confirm);
        var reduced = Xbox360Composer.Compose(dashboard.Frame);
        Assert(reduced.ReducedMotion && reduced.TransitionDurationMilliseconds == 0, "reduced motion did not disable composition transition");
        return Task.CompletedTask;
    }

    static Task InstallerCompositionSetup()
    {
        var installer = new InstallerExperience { VisualTransitionDuration = TimeSpan.Zero, DarkTransitionDuration = TimeSpan.Zero };
        installer.Handle(InputButton.Confirm);
        installer.Update(TimeSpan.Zero);
        installer.Update(TimeSpan.Zero);
        var projection = XboxInstallerPresentation.Project(installer.Frame);
        var commands = XboxInstallerComposer.Compose(projection);
        Assert(commands.Any(command => command.Role == "installer-surface" && command.Color == Xbox360Color.FromHex(DesignTokens.SetupBlue)), "setup surface is not blue");
        Assert(commands.Any(command => command.Role == "installer-focus-ring"), "installer focus ring missing");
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
