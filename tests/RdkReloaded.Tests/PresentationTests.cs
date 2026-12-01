using RdkReloaded.Experience;
using RdkReloaded.Design;

static class PresentationTests
{
    public static (string Name, Func<Task> Execute)[] All =>
    [
        ("presentation settings toggle motion, accent and safe mode", SettingsToggles),
        ("presentation Guide tabs wrap and close with Back", GuideTabsWrapAndClose),
        ("presentation Guide About opens the independent disclosure", GuideAboutOpensDisclosure),
        ("presentation library confirm toggles favorite without launching", LibraryFavoriteIntent),
        ("presentation empty provider stays visibly unavailable", EmptyProviderIsHonest),
        ("Xbox 360 layout stays within the overscan-safe 720p surface", Xbox360LayoutIsSafe),
        ("Xbox 360 tile viewport bounds focus without allocations", Xbox360ViewportBoundsFocus),
        ("Xbox 360 library result list bounds selection and remains honest", XboxLibraryResultListIsBounded),
        ("Xbox 360 installer projection keeps setup focus and simulation explicit", XboxInstallerProjectionIsSafe),
        ("Xbox system/storage projection bounds rows and blocks destructive actions", XboxSystemStorageIsSafe)
    ];

    static Task SettingsToggles()
    {
        var dashboard = new Dashboard();
        for (var index = 0; index < 4; index++) dashboard.Handle(InputButton.Right);
        Assert(dashboard.Section == DashboardSection.Settings, "settings section not reached");

        Assert(!dashboard.ReducedMotion, "reduced motion should start disabled");
        dashboard.Handle(InputButton.Confirm);
        Assert(dashboard.ReducedMotion, "motion setting did not toggle");

        var accent = dashboard.AccentName;
        dashboard.Handle(InputButton.Down);
        dashboard.Handle(InputButton.Confirm);
        Assert(dashboard.AccentName != accent, "accent did not cycle");

        Assert(!dashboard.SafeMode, "safe mode should start disabled");
        dashboard.Handle(InputButton.Down);
        dashboard.Handle(InputButton.Confirm);
        Assert(dashboard.SafeMode, "safe mode did not toggle");
        return Task.CompletedTask;
    }

    static Task GuideTabsWrapAndClose()
    {
        var dashboard = new Dashboard();
        dashboard.Handle(InputButton.QuickMenu);
        Assert(dashboard.Frame.Guide.IsOpen, "guide did not open");
        Assert(!dashboard.Frame.Guide.GuideButtonAvailable, "guide button capture must not be assumed");

        var first = dashboard.Frame.Guide.Tab;
        dashboard.Handle(InputButton.Right);
        Assert(dashboard.Frame.Guide.Tab != first, "guide tab did not advance");

        for (var index = 0; index < 4; index++) dashboard.Handle(InputButton.Right);
        Assert(dashboard.Frame.Guide.Tab == first, "guide tabs did not wrap");

        dashboard.Handle(InputButton.Back);
        Assert(!dashboard.QuickMenuOpen, "Back did not close the guide");
        return Task.CompletedTask;
    }

    static Task GuideAboutOpensDisclosure()
    {
        var dashboard = new Dashboard();
        dashboard.Handle(InputButton.QuickMenu);
        dashboard.Handle(InputButton.Left);
        Assert(dashboard.Frame.Guide.Tab == GuideTab.Settings, "guide did not wrap to Settings tab");

        for (var index = 0; index < 3; index++) dashboard.Handle(InputButton.Down);
        dashboard.Handle(InputButton.Confirm);
        Assert(dashboard.HiddenAboutOpen, "About did not open the disclosure");
        Assert(!dashboard.QuickMenuOpen, "guide should close after About");
        return Task.CompletedTask;
    }

    static Task LibraryFavoriteIntent()
    {
        var dashboard = new Dashboard([new LibraryEntry("alpha", "Alpha", LibraryContentKind.Game, "Games", false, null, "Host item")]);
        dashboard.Handle(InputButton.Right);
        Assert(dashboard.Section == DashboardSection.Library, "library section not reached");

        dashboard.Handle(InputButton.Confirm);
        Assert(dashboard.LastAction == DashboardAction.SelectContent, "library selection intent missing");
        Assert(dashboard.Library.Frame.Entries[0].IsFavorite, "favorite was not toggled");
        Assert(dashboard.Notice?.Contains("not connected", StringComparison.OrdinalIgnoreCase) == true,
            "selection must disclose that launch adapters are not connected");
        return Task.CompletedTask;
    }

    static Task EmptyProviderIsHonest()
    {
        var dashboard = new Dashboard(Array.Empty<LibraryEntry>());
        Assert(dashboard.Library.Frame.Entries.Count == 0, "empty provider should expose no entries");

        dashboard.Handle(InputButton.Right);
        Assert(dashboard.Section == DashboardSection.Library, "library section not reached");
        Assert(dashboard.Frame.Cards.Count == 1 && dashboard.Frame.Cards[0].State == "Unavailable",
            "empty provider must be surfaced as unavailable");
        Assert(dashboard.Frame.ContentSource.Contains("No discovery source", StringComparison.OrdinalIgnoreCase),
            "content source must state that discovery is not connected");
        Assert(dashboard.Frame.HeroTitle is null, "empty provider must not fabricate a hero title");
        return Task.CompletedTask;
    }

    static Task Xbox360LayoutIsSafe()
    {
        var layout = Xbox360Layout.Create();
        Assert(layout.Width == 1280 && layout.Height == 720, "reference render target changed");
        Assert(layout.SafeArea.X == 64 && layout.SafeArea.Y == 36, "overscan-safe margins changed");
        Assert(layout.Navigation.X >= layout.SafeArea.X && layout.Footer.Bottom <= layout.SafeArea.Bottom, "layout escaped safe area");
        Assert(layout.VisibleColumns == 4 && layout.VisibleRows >= 1, "720p tile budget changed");
        var finalTile = layout.TileAt(layout.VisibleTileCapacity - 1);
        Assert(finalTile.Right <= layout.Content.Right && finalTile.Bottom <= layout.Content.Bottom, "visible tile escaped content bounds");
        return Task.CompletedTask;
    }

    static Task Xbox360ViewportBoundsFocus()
    {
        var viewport = Xbox360TileViewport.Create(itemCount: 20, focusedIndex: 19, visibleCapacity: 8);
        Assert(viewport.FocusedIndex == 19 && viewport.FirstVisibleIndex == 12, "viewport did not retain final focused item");
        var empty = Xbox360TileViewport.Create(itemCount: 0, focusedIndex: 42, visibleCapacity: 0);
        Assert(empty.FirstVisibleIndex == 0 && empty.FocusedIndex == 0 && empty.VisibleCapacity == 1, "empty viewport was not safely bounded");
        return Task.CompletedTask;
    }

    static Task XboxLibraryResultListIsBounded()
    {
        var library = new XboxLibraryResults();
        Assert(library.Frame.SourceState == XboxLibrarySourceState.Unavailable && library.Frame.CandidateCount == 0,
            "library should begin unavailable without a source");
        library.BeginScan();
        Assert(library.Frame.SourceState == XboxLibrarySourceState.Scanning, "scan state was not surfaced");
        library.ReplaceResults(Enumerable.Range(0, 10).Select(index =>
            new XboxLibraryResult($"id-{index}", $"Candidate {index}", index == 0 ? XboxLibraryResultState.XexSignatureVerified : XboxLibraryResultState.Candidate,
                index == 0 ? "XEX2 signature verified; launch support remains unverified." : "Candidate path only.")));
        for (var index = 0; index < 12; index++) library.MoveSelection(1);
        var frame = library.Frame;
        Assert(frame.SourceState == XboxLibrarySourceState.Ready && frame.CandidateCount == 10, "candidate count was not exposed");
        Assert(frame.SelectedIndex == 9 && frame.FirstVisibleIndex == 2 && frame.VisibleCount == 8, "visible result window was not bounded");
        Assert(library.SelectedResult?.State == XboxLibraryResultState.Candidate, "selected result state changed unexpectedly");
        library.SetUnavailable("Storage adapter disconnected.");
        Assert(library.Frame.SourceState == XboxLibrarySourceState.Unavailable && library.Frame.Status.Contains("disconnected", StringComparison.OrdinalIgnoreCase),
            "unavailable state was not surfaced");
        return Task.CompletedTask;
    }

    static Task XboxInstallerProjectionIsSafe()
    {
        var installer = new InstallerExperience { ReducedMotion = true };
        var intro = XboxInstallerPresentation.Project(installer.Frame);
        Assert(intro.Surface == XboxInstallerSurface.Intro && intro.IsSimulation && intro.ReducedMotion, "intro projection lost simulation or motion state");
        Assert(intro.Layout.SafeArea.X == 64 && intro.Layout.SafeArea.Y == 36, "installer layout escaped 720p safe area");
        installer.Handle(InputButton.Confirm);
        installer.Update(TimeSpan.FromSeconds(10));
        installer.Update(TimeSpan.FromSeconds(10));
        var setup = XboxInstallerPresentation.Project(installer.Frame);
        Assert(setup.Surface == XboxInstallerSurface.Setup && setup.ShowsSetupOptions && setup.FocusedSetupOptionIndex == 0, "setup focus was not projected");
        installer.Handle(InputButton.Confirm);
        var progress = XboxInstallerPresentation.Project(installer.Frame);
        Assert(progress.Surface == XboxInstallerSurface.Progress && progress.CanCancel && progress.RequiresOperationAdapter && progress.IsSimulation,
            "progress projection implied an unsafe real operation");
        Assert(XboxInstallerPresentation.NormalizeFocus((SetupChoice)99) == SetupChoice.Install, "invalid focus was not bounded");
        return Task.CompletedTask;
    }

    static Task XboxSystemStorageIsSafe()
    {
        var presentation = new XboxSystemStoragePresentation();
        presentation.ReplaceSystemRows(Enumerable.Range(0, 12).Select(index => new XboxSystemInfoRow($"Metric {index}", "Unavailable", XboxDataState.Unavailable)), XboxDataState.Unavailable, "System adapter unavailable.");
        presentation.ReplaceStorageRows(Enumerable.Range(0, 12).Select(index => new XboxStorageRow($"row-{index}", $"Entry {index}", XboxStorageEntryKind.File, index, XboxDataState.Verified)), XboxDataState.Verified, "Read-only storage list supplied.");
        for (var index = 0; index < 20; index++) presentation.MoveStorageSelection(1);
        var frame = presentation.Frame();
        Assert(frame.Layout.SafeArea.X == 64 && frame.SystemRows.Count == 10, "system rows were not bounded for 720p");
        Assert(frame.SelectedStorageIndex == 11 && frame.FirstVisibleStorageIndex == 2 && frame.VisibleStorageCount == 10, "storage focus window was not bounded");
        Assert(presentation.RequestStorageAction(XboxStorageAction.DeleteRequested) == XboxStorageAction.Blocked, "destructive storage action was not blocked");
        Assert(presentation.Frame().Status.Contains("never executes", StringComparison.OrdinalIgnoreCase), "blocked action did not explain the safety boundary");
        return Task.CompletedTask;
    }

    static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
