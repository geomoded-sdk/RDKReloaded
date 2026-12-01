using RdkReloaded.Experience;
using RdkReloaded.Discovery;
using RdkReloaded.Patching;
using RdkReloaded.Settings;

var tests = new (string Name, Func<Task> Execute)[]
{
    ("inspector recognizes XEX2 and hashes input", InspectorRecognizesXex2),
    ("patcher backs up and verifies a separate output", PatcherCopiesSafely),
    ("patcher blocks source overwrite", PatcherBlocksOverwrite),
    ("patcher blocks a critical executable name before backup", PatcherBlocksCriticalName),
    ("patcher session presents a safe separate-output suggestion", PatcherSessionSuggestsOutput),
    ("installer advances only through safe simulation stages", InstallerStages),
    ("installer transition cadence honors reduced motion", InstallerTransitionAccessibility),
    ("dashboard exposes quick menu fallback and hidden disclosure", DashboardNavigation),
    ("Guide navigates to settings without a dead end", GuideNavigation),
    ("keyboard fallback exposes the quick menu action", KeyboardQuickMenuFallback),
    ("dashboard reports actions without attempting a platform launch", DashboardActivation),
    ("library presentation filters, de-duplicates and tracks favorites", LibraryPresentationFilters),
    ("PC discovery identifies XEX2 candidates and safely caches them", HostDiscoveryScansAndCaches),
    ("settings persist through atomic replacement", SettingsPersist)
};
tests = [.. tests, .. PresentationTests.All, .. Xbox360CompositionTests.All, .. BootExperienceTests.All];
var failures = 0;
foreach (var test in tests)
{
    try { await test.Execute(); Console.WriteLine($"PASS {test.Name}"); }
    catch (Exception error) { failures++; Console.Error.WriteLine($"FAIL {test.Name}: {error.Message}"); }
}
return failures == 0 ? 0 : 1;

static async Task InspectorRecognizesXex2()
{
    await using var fixture = await FixtureAsync("sample.xex", "XEX2"u8.ToArray());
    var info = XexInspector.Inspect(fixture.Path);
    Assert(info.Integrity == IntegrityState.Valid, info.Detail);
    Assert(info.Sha256.Length == 64, "hash missing");
}

static async Task PatcherCopiesSafely()
{
    await using var fixture = await FixtureAsync("input.xex", "XEX2 safe fixture"u8.ToArray());
    var output = Path.Combine(fixture.Directory, "patched.xex");
    var result = await new PatchService().ExecuteAsync(fixture.Path, output, new VerifiedCopyOperation());
    Assert(result.Success, result.Message);
    Assert(File.Exists(output), "output missing");
    Assert(result.BackupPath is not null && File.Exists(result.BackupPath), "backup missing");
    Assert(File.ReadAllBytes(fixture.Path).SequenceEqual(File.ReadAllBytes(output)), "output differs");
}

static async Task PatcherBlocksOverwrite()
{
    await using var fixture = await FixtureAsync("input.xex", "XEX2 safe fixture"u8.ToArray());
    var result = await new PatchService().ExecuteAsync(fixture.Path, fixture.Path, new VerifiedCopyOperation());
    Assert(!result.Success && result.Message.Contains("separate", StringComparison.OrdinalIgnoreCase), "overwrite was not blocked");
}

static async Task PatcherBlocksCriticalName()
{
    await using var fixture = await FixtureAsync("dash.xex", "XEX2 safe fixture"u8.ToArray());
    var output = Path.Combine(fixture.Directory, "development-copy.xex");
    var result = await new PatchService().ExecuteAsync(fixture.Path, output, new VerifiedCopyOperation());
    Assert(!result.Success && result.Message.Contains("Critical", StringComparison.OrdinalIgnoreCase), "critical input was not blocked");
    Assert(!File.Exists(Path.Combine(fixture.Directory, "rdk-backups")), "backup should not be created for a blocked input");
}

static async Task PatcherSessionSuggestsOutput()
{
    await using var fixture = await FixtureAsync("input.xex", "XEX2 safe fixture"u8.ToArray());
    var session = new PatcherSession();
    var info = session.SelectInput(fixture.Path);
    Assert(info.CanSafelyProcess, "fixture was rejected");
    Assert(session.OutputPath is not null && !string.Equals(session.OutputPath, fixture.Path, StringComparison.OrdinalIgnoreCase), "unsafe output suggestion");
    Assert(session.OutputPath!.Contains("rdk-output", StringComparison.OrdinalIgnoreCase), "output folder missing");
}

static Task InstallerStages()
{
    var installer = new InstallerExperience { VisualTransitionDuration = TimeSpan.Zero, DarkTransitionDuration = TimeSpan.Zero, PreparationDuration = TimeSpan.Zero };
    installer.Handle(InputButton.Confirm); installer.Update(TimeSpan.Zero); installer.Update(TimeSpan.Zero);
    Assert(installer.Stage == InstallerStage.Setup, "setup not reached");
    installer.Handle(InputButton.Confirm); Assert(installer.Stage == InstallerStage.Preparing, "install selection failed");
    installer.Handle(InputButton.Cancel); Assert(installer.Stage == InstallerStage.Setup, "safe cancellation failed");
    return Task.CompletedTask;
}

static Task InstallerTransitionAccessibility()
{
    var installer = new InstallerExperience();
    installer.Handle(InputButton.Confirm);
    Assert(installer.Frame.Tone == TransitionTone.Black, "transition should begin with a dark frame");
    installer.Update(TimeSpan.FromMilliseconds(600));
    Assert(installer.Frame.Tone == TransitionTone.White, "transition cadence should be deliberately slow and predictable");
    installer.ReducedMotion = true;
    Assert(installer.Frame.Tone == TransitionTone.Black, "reduced motion must suppress white alternation");
    return Task.CompletedTask;
}

static Task DashboardNavigation()
{
    var dashboard = new Dashboard();
    dashboard.Handle(InputButton.QuickMenu); Assert(dashboard.Frame.QuickMenuOpen, "quick menu not open");
    dashboard.Handle(InputButton.Back); Assert(!dashboard.Frame.QuickMenuOpen, "quick menu not closed");
    dashboard.Handle(InputButton.SecretAbout); Assert(dashboard.Frame.HiddenAboutOpen, "disclosure not open");
    return Task.CompletedTask;
}

static Task GuideNavigation()
{
    var dashboard = new Dashboard();
    dashboard.Handle(InputButton.QuickMenu);
    for (var index = 0; index < 4; index++) dashboard.Handle(InputButton.Down);
    dashboard.Handle(InputButton.Confirm);
    Assert(dashboard.Section == DashboardSection.Settings, "Guide did not select Settings");
    Assert(!dashboard.Frame.QuickMenuOpen, "Guide should close after selection");
    return Task.CompletedTask;
}

static Task KeyboardQuickMenuFallback()
{
    var router = new InputRouter();
    Assert(router.FromKeyboard(ConsoleKey.Tab) == InputButton.QuickMenu, "Tab should map to the supported quick-menu action");
    Assert(router.FromKeyboard(ConsoleKey.Escape) == InputButton.Back, "Escape should map to Back");
    return Task.CompletedTask;
}

static Task DashboardActivation()
{
    var dashboard = new Dashboard();
    dashboard.Handle(InputButton.Down);
    dashboard.Handle(InputButton.Confirm);
    Assert(dashboard.LastAction == DashboardAction.OpenInstaller, "expected installer intent");
    Assert(dashboard.Frame.Notice?.Contains("never alters", StringComparison.OrdinalIgnoreCase) == true, "safe action notice missing");
    return Task.CompletedTask;
}

static Task LibraryPresentationFilters()
{
    var library = new LibraryPresentation(
    [
        new("a", "Alpha tool", LibraryContentKind.Tool, "Tools", false, null, "Host item"),
        new("A", "Duplicate", LibraryContentKind.Tool, "Tools", false, null, "Ignored duplicate"),
        new("b", "Bravo game", LibraryContentKind.Game, "Games", false, DateTimeOffset.UtcNow, "Reported by test provider")
    ]);
    Assert(library.Frame.Entries.Count == 2, "duplicate library IDs were not removed");
    library.SetSearchQuery("bravo");
    Assert(library.Frame.Entries.Single().Id == "b", "search did not narrow entries");
    library.SetSearchQuery(null);
    Assert(library.ToggleFavorite("a"), "favorite toggle failed");
    Assert(library.Frame.Entries.First().Id == "a", "favorite should sort first");
    library.SetCategory("Games");
    Assert(library.Frame.Entries.Single().Id == "b", "category filter failed");
    return Task.CompletedTask;
}

static async Task HostDiscoveryScansAndCaches()
{
    var root = Path.Combine(Path.GetTempPath(), "rdk-reloaded-discovery", Guid.NewGuid().ToString("N"));
    var nested = Path.Combine(root, "Games", "Alpha");
    Directory.CreateDirectory(nested);
    await File.WriteAllBytesAsync(Path.Combine(nested, "default.xex"), "XEX2 mock development candidate"u8.ToArray());
    await File.WriteAllBytesAsync(Path.Combine(nested, "invalid.xex"), "not an xex"u8.ToArray());
    var cache = Path.Combine(root, "cache", "library.json");
    var discovery = new HostLibraryDiscovery();
    var scanned = await discovery.LoadOrScanAsync([root, root], cache, refresh: true);
    Assert(!scanned.FromCache && scanned.Entries.Count == 1 && scanned.InvalidCandidates == 1, "discovery did not filter candidates correctly");
    Assert(scanned.Entries[0].Availability.Contains("unverified", StringComparison.OrdinalIgnoreCase), "candidate launchability was overstated");
    var cached = await discovery.LoadOrScanAsync([root], cache);
    Assert(cached.FromCache && cached.Entries.Count == 1, "discovery cache was not reused");
    Directory.Delete(root, true);
}

static async Task SettingsPersist()
{
    var root = Path.Combine(Path.GetTempPath(), "rdk-reloaded-tests", Guid.NewGuid().ToString("N"));
    var path = Path.Combine(root, "settings.json");
    var expected = new RdkSettings(true, 45, true, "dim");
    await SettingsStore.SaveAsync(path, expected);
    Assert(expected == await SettingsStore.LoadAsync(path), "settings round trip failed");
    Directory.Delete(root, true);
}

static async Task<Fixture> FixtureAsync(string name, byte[] data)
{
    var directory = Path.Combine(Path.GetTempPath(), "rdk-reloaded-tests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var path = Path.Combine(directory, name);
    await File.WriteAllBytesAsync(path, data);
    return new Fixture(directory, path);
}

static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

sealed class Fixture(string directory, string path) : IAsyncDisposable
{
    public string Directory { get; } = directory;
    public string Path { get; } = path;
    public ValueTask DisposeAsync() { if (System.IO.Directory.Exists(Directory)) System.IO.Directory.Delete(Directory, true); return ValueTask.CompletedTask; }
}
