using RdkReloaded.Experience;

static class PresentationTests
{
    public static (string Name, Func<Task> Execute)[] All =>
    [
        ("presentation settings toggle motion, accent and safe mode", SettingsToggles),
        ("presentation Guide tabs wrap and close with Back", GuideTabsWrapAndClose),
        ("presentation Guide About opens the independent disclosure", GuideAboutOpensDisclosure),
        ("presentation library confirm toggles favorite without launching", LibraryFavoriteIntent),
        ("presentation empty provider stays visibly unavailable", EmptyProviderIsHonest)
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

    static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
