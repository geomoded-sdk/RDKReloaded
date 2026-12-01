using RdkReloaded.Design;

namespace RdkReloaded.Experience;

public enum DashboardSection { Home, Library, Applications, Tools, Settings, SystemInformation }

public sealed record DashboardCard(string Title, string Subtitle, string State);

/// <summary>Host-side intent for a confirmed dashboard card. None of these launch console code.</summary>
public enum DashboardAction { None, OpenInstaller, OpenSettings, OpenLibrary, ShowAbout, SelectContent, Unavailable }

public sealed record DashboardFrame(
    DashboardSection Section,
    int FocusIndex,
    bool QuickMenuOpen,
    bool HiddenAboutOpen,
    IReadOnlyList<DashboardCard> Cards,
    string SystemStatus,
    string ContentSource,
    string SectionTitle,
    string SectionSubtitle,
    string? HeroTitle,
    string? HeroSubtitle,
    IReadOnlyList<DashboardCard> Recent,
    string? Notice,
    bool ReducedMotion,
    string AccentName,
    bool SafeMode,
    GuideFrame Guide);

public sealed class Dashboard
{
    private static readonly DashboardSection[] Sections = Enum.GetValues<DashboardSection>();
    private static readonly string[] Accents = ["green", "teal", "blue", "amber"];
    private int _sectionIndex;
    private int _focus;
    private int _accentIndex;
    private string? _notice;

    public Dashboard() : this(new LibraryPresentation()) { }

    public Dashboard(LibraryPresentation library) => Library = library;

    public Dashboard(IEnumerable<LibraryEntry> entries) : this(new LibraryPresentation(entries)) { }

    public LibraryPresentation Library { get; }
    public GuideExperience Guide { get; } = new();
    public bool HiddenAboutOpen { get; private set; }
    public bool QuickMenuOpen => Guide.IsOpen;
    public bool ReducedMotion { get; private set; }
    public bool SafeMode { get; private set; }
    public string AccentName => Accents[_accentIndex];
    public DashboardSection Section => Sections[_sectionIndex];
    public DashboardAction? LastAction { get; private set; }
    public string? Notice => _notice;
    /// <summary>Static geometry for a target adapter; callers can cache it and avoid per-frame layout work.</summary>
    public Xbox360DashboardLayout GetXbox360Layout(int width = Xbox360Layout.ReferenceWidth, int height = Xbox360Layout.ReferenceHeight) => Xbox360Layout.Create(width, height);

    public DashboardFrame Frame
    {
        get
        {
            var section = Section;
            var entries = Library.Frame.Entries;
            var recent = entries
                .Where(entry => entry.LastUsedUtc is not null)
                .OrderByDescending(entry => entry.LastUsedUtc)
                .Take(4)
                .Select(entry => new DashboardCard(entry.Title, entry.Category, entry.Availability))
                .ToList();
            return new DashboardFrame(
                section,
                _focus,
                QuickMenuOpen,
                HiddenAboutOpen,
                CardsFor(section),
                SystemStatus(),
                ContentSource(),
                SectionTitle(section),
                SectionSubtitle(section),
                entries.FirstOrDefault()?.Title,
                entries.FirstOrDefault()?.Category,
                recent,
                _notice,
                ReducedMotion,
                AccentName,
                SafeMode,
                Guide.Frame(GuideEntries(Guide.Tab), GuideHint()));
        }
    }

    public void Handle(InputButton input)
    {
        if (input.HasFlag(InputButton.SecretAbout)) { HiddenAboutOpen = !HiddenAboutOpen; return; }
        if (input.HasFlag(InputButton.QuickMenu))
        {
            if (Guide.IsOpen) Guide.Close();
            else Guide.Open();
            return;
        }
        if (HiddenAboutOpen && input.HasFlag(InputButton.Back)) { HiddenAboutOpen = false; return; }
        if (Guide.IsOpen)
        {
            var activated = Guide.Handle(input, GuideEntries(Guide.Tab));
            if (activated is not null) ActivateGuide(activated);
            return;
        }
        if (input.HasFlag(InputButton.Left)) { MoveSection(-1); return; }
        if (input.HasFlag(InputButton.Right)) { MoveSection(1); return; }

        var max = Math.Max(0, CardsFor(Section).Count - 1);
        if (input.HasFlag(InputButton.Up)) _focus = Math.Max(0, _focus - 1);
        if (input.HasFlag(InputButton.Down)) _focus = Math.Min(max, _focus + 1);
        _focus = Math.Min(_focus, max);

        if (input.HasFlag(InputButton.Confirm)) Activate(Section, _focus);
    }

    private void MoveSection(int delta)
    {
        _sectionIndex = (_sectionIndex + delta + Sections.Length) % Sections.Length;
        _focus = 0;
    }

    private void GoTo(DashboardSection section, string? notice = null)
    {
        _sectionIndex = Array.IndexOf(Sections, section);
        _focus = 0;
        if (notice is not null) _notice = notice;
    }

    private void Activate(DashboardSection section, int index)
    {
        switch (section)
        {
            case DashboardSection.Home:
                ActivateHome(index);
                break;
            case DashboardSection.Library:
                ActivateLibrary(index);
                break;
            case DashboardSection.Applications:
                SelectContent(Library.Frame.Entries.Where(entry => entry.Kind == LibraryContentKind.Application).ElementAtOrDefault(index));
                break;
            case DashboardSection.Tools:
                LastAction = DashboardAction.Unavailable;
                _notice = index switch
                {
                    0 => "The verified-copy XEX workflow runs from the development host CLI.",
                    1 => "No writable console storage adapter is connected.",
                    2 => "No metadata or cover-cache adapter is connected.",
                    _ => "Diagnostics report the development host only; no Xbox 360 adapter is verified."
                };
                break;
            case DashboardSection.Settings:
                ActivateSetting(index);
                break;
            default:
                LastAction = DashboardAction.Unavailable;
                _notice = "System information is read-only; adapters are not connected.";
                break;
        }
    }

    private void ActivateHome(int index)
    {
        switch (index)
        {
            case 0:
                LastAction = DashboardAction.SelectContent;
                _notice = "Content launch is unavailable: discovery and launch adapters are not connected.";
                break;
            case 1:
                LastAction = DashboardAction.OpenInstaller;
                _notice = "The installer is a labeled simulation; it never alters system files or console settings.";
                break;
            case 2:
                LastAction = DashboardAction.OpenLibrary;
                GoTo(DashboardSection.Library);
                break;
            case 3:
                LastAction = DashboardAction.OpenSettings;
                GoTo(DashboardSection.Settings);
                break;
            default:
                LastAction = DashboardAction.None;
                break;
        }
    }

    private void ActivateLibrary(int index)
    {
        var entry = Library.Frame.Entries.ElementAtOrDefault(index);
        if (entry is null) { LastAction = DashboardAction.Unavailable; _notice = Library.Frame.EmptyMessage; return; }
        Library.ToggleFavorite(entry.Id);
        LastAction = DashboardAction.SelectContent;
        _notice = $"{entry.Title}: favorite toggled. Launch adapters are not connected, so nothing was started.";
    }

    private void ActivateSetting(int index)
    {
        switch (index)
        {
            case 0:
                ReducedMotion = !ReducedMotion;
                _notice = ReducedMotion ? "Reduced motion enabled." : "Full motion enabled.";
                break;
            case 1:
                _accentIndex = (_accentIndex + 1) % Accents.Length;
                _notice = $"Accent set to {AccentName}.";
                break;
            case 2:
                SafeMode = !SafeMode;
                _notice = SafeMode ? "Safe mode enabled." : "Safe mode disabled.";
                break;
            default:
                HiddenAboutOpen = !HiddenAboutOpen;
                LastAction = DashboardAction.ShowAbout;
                break;
        }
    }

    private void ActivateGuide(GuideEntry entry)
    {
        switch (entry.Title)
        {
            case "Dashboard":
                GoTo(DashboardSection.Home);
                Guide.Close();
                break;
            case "Library":
                GoTo(DashboardSection.Library);
                Guide.Close();
                break;
            case "Settings":
                GoTo(DashboardSection.Settings);
                Guide.Close();
                break;
            case "About":
                HiddenAboutOpen = true;
                LastAction = DashboardAction.ShowAbout;
                Guide.Close();
                break;
            case "Motion":
                ReducedMotion = !ReducedMotion;
                _notice = ReducedMotion ? "Reduced motion enabled." : "Full motion enabled.";
                break;
            case "Accent":
                _accentIndex = (_accentIndex + 1) % Accents.Length;
                _notice = $"Accent set to {AccentName}.";
                break;
            case "Safe mode":
                SafeMode = !SafeMode;
                _notice = SafeMode ? "Safe mode enabled." : "Safe mode disabled.";
                break;
            default:
                LastAction = DashboardAction.SelectContent;
                _notice = $"{entry.Title} selected. Launch adapters are not connected, so nothing was started.";
                Guide.Close();
                break;
        }
    }

    private void SelectContent(LibraryEntry? entry)
    {
        if (entry is null) { LastAction = DashboardAction.Unavailable; _notice = "No content is available from the attached provider."; return; }
        LastAction = DashboardAction.SelectContent;
        _notice = $"{entry.Title} selected. Launch adapters are not connected, so nothing was started.";
    }

    private IReadOnlyList<DashboardCard> CardsFor(DashboardSection section) => section switch
    {
        DashboardSection.Home => HomeCards(),
        DashboardSection.Library => LibraryCards(),
        DashboardSection.Applications => ApplicationCards(),
        DashboardSection.Tools => ToolCards(),
        DashboardSection.Settings => SettingCards(),
        _ => SystemCards()
    };

    private IReadOnlyList<DashboardCard> HomeCards()
    {
        var entries = Library.Frame.Entries;
        var featured = entries.FirstOrDefault();
        return
        [
            featured is null
                ? new DashboardCard("RDK Reloaded", "No library provider is attached", "Development")
                : new DashboardCard(featured.Title, featured.Category, featured.Availability),
            new DashboardCard("Installer", "Installation simulation — never alters system files", "Simulation"),
            new DashboardCard("Library", $"{entries.Count} presentation entries", "Development host"),
            new DashboardCard("Quick settings", "Motion, accent, and disclosure", "Ready")
        ];
    }

    private IReadOnlyList<DashboardCard> LibraryCards()
    {
        var entries = Library.Frame.Entries;
        if (entries.Count == 0) return [new DashboardCard("No content", Library.Frame.EmptyMessage, "Unavailable")];
        return entries
            .Select(entry => new DashboardCard(
                entry.Title,
                entry.Category,
                $"{(entry.IsFavorite ? "★ Favorite" : entry.Kind.ToString())} • {entry.Availability}"))
            .ToList();
    }

    private IReadOnlyList<DashboardCard> ApplicationCards()
    {
        var entries = Library.Frame.Entries.Where(entry => entry.Kind == LibraryContentKind.Application).ToList();
        if (entries.Count == 0) return [new DashboardCard("No applications", "The attached provider reported no applications", "Unavailable")];
        return entries
            .Select(entry => new DashboardCard(entry.Title, entry.Category, entry.Availability))
            .ToList();
    }

    private static IReadOnlyList<DashboardCard> ToolCards() =>
    [
        new("XEX Patcher", "Verified-copy safety workflow", "Available"),
        new("Storage", "Console storage adapter", "Unavailable"),
        new("Metadata & covers", "Local metadata and cover cache", "Unavailable"),
        new("Diagnostics", "Platform adapter status", "Development")
    ];

    private IReadOnlyList<DashboardCard> SettingCards() =>
    [
        new("Motion", ReducedMotion ? "Reduced motion is enabled" : "Animated transitions are enabled", ReducedMotion ? "On" : "Off"),
        new("Accent", "Dashboard focus accent color", AccentName),
        new("Safe mode", "Restrict operations in development", SafeMode ? "On" : "Off"),
        new("About", "Independent project disclosure", HiddenAboutOpen ? "Open" : "Available")
    ];

    private IReadOnlyList<DashboardCard> SystemCards() =>
    [
        new("Target runtime", "Portable development host; no Xbox 360 adapter verified", "Development"),
        new("Controller", "Keyboard fallback active; Guide capture not assumed", "Limited"),
        new("Storage", "No writable console storage adapter detected", "Unavailable"),
        new("Library", ContentSource(), Library.Frame.Entries.Count == 0 ? "Unavailable" : "Unverified")
    ];

    private string ContentSource()
    {
        var frame = Library.Frame;
        if (frame.Entries.Count == 0) return "No discovery source connected";
        return frame.Query.Length == 0 && frame.Category is null
            ? "Host presentation entries • discovery adapter not connected"
            : "Filtered host presentation entries • discovery adapter not connected";
    }

    private string SystemStatus() => SafeMode
        ? "Development mode • safe mode • no console services detected"
        : "Development mode • no console services detected";

    private static string SectionTitle(DashboardSection section) => section switch
    {
        DashboardSection.Home => "Home",
        DashboardSection.Library => "Library",
        DashboardSection.Applications => "Applications",
        DashboardSection.Tools => "Tools",
        DashboardSection.Settings => "Settings",
        _ => "System information"
    };

    private static string SectionSubtitle(DashboardSection section) => section switch
    {
        DashboardSection.Home => "Recent content, installer, and quick actions",
        DashboardSection.Library => "Entries reported by the attached presentation provider",
        DashboardSection.Applications => "Applications reported by the attached presentation provider",
        DashboardSection.Tools => "Development utilities and adapter status",
        DashboardSection.Settings => "Motion, appearance, and independent-project disclosure",
        _ => "Target runtime, input, and storage adapter status"
    };

    private IReadOnlyList<GuideEntry> GuideEntries(GuideTab tab) => tab switch
    {
        GuideTab.Home => HomeGuide(),
        GuideTab.Recent => RecentGuide(),
        GuideTab.Library => LibraryGuide(),
        GuideTab.Notifications => [new GuideEntry("No new notifications", "RDK Reloaded development build", "Empty", false)],
        _ => SettingsGuide()
    };

    private IReadOnlyList<GuideEntry> HomeGuide()
    {
        var entries = Library.Frame.Entries;
        var resume = entries.FirstOrDefault(entry => entry.LastUsedUtc is not null);
        return
        [
            new GuideEntry("Dashboard", "Return to the Home section", "Ready"),
            new GuideEntry("Resume", resume?.Title ?? "No recent content", resume is null ? "Unavailable" : "Ready", resume is not null),
            new GuideEntry("Library", $"{entries.Count} presentation entries", "Ready"),
            new GuideEntry("Recent", $"{entries.Count(entry => entry.LastUsedUtc is not null)} recently used", "Ready"),
            new GuideEntry("Settings", "Motion, accent, and safe mode", "Ready")
        ];
    }

    private IReadOnlyList<GuideEntry> RecentGuide()
    {
        var recent = Library.Frame.Entries
            .Where(entry => entry.LastUsedUtc is not null)
            .OrderByDescending(entry => entry.LastUsedUtc)
            .Take(5)
            .ToList();
        return recent.Count == 0
            ? [new GuideEntry("No recent content", "Use or inspect content to populate this list", "Empty", false)]
            : recent.Select(entry => new GuideEntry(entry.Title, entry.Category, entry.Availability)).ToList();
    }

    private IReadOnlyList<GuideEntry> LibraryGuide()
    {
        var entries = Library.Frame.Entries;
        return entries.Count == 0
            ? [new GuideEntry("No content", "The attached provider reported no entries", "Unavailable", false)]
            : entries.Select(entry => new GuideEntry(entry.Title, entry.Category, entry.Kind.ToString())).ToList();
    }

    private IReadOnlyList<GuideEntry> SettingsGuide() =>
    [
        new GuideEntry("Motion", ReducedMotion ? "Reduced motion" : "Full motion", ReducedMotion ? "On" : "Off"),
        new GuideEntry("Accent", "Focus accent color", AccentName),
        new GuideEntry("Safe mode", "Restrict development operations", SafeMode ? "On" : "Off"),
        new GuideEntry("About", "Independent project disclosure", HiddenAboutOpen ? "Open" : "Available")
    ];

    private string GuideHint() => Guide.GuideButtonAvailable
        ? "Guide button captured by this environment."
        : "Guide button capture is not assumed. Quick menu (Tab / QuickMenu) is the supported fallback.";
}
