namespace RdkReloaded.Experience;

/// <summary>Xbox One-inspired Guide overlay tabs. Guide-button capture is never assumed; QuickMenu is the fallback.</summary>
public enum GuideTab { Home, Recent, Library, Notifications, Settings }

public sealed record GuideEntry(string Title, string Detail, string State, bool Actionable = true);

public sealed record GuideFrame(
    bool IsOpen,
    GuideTab Tab,
    int FocusIndex,
    IReadOnlyList<GuideEntry> Entries,
    string Hint,
    bool GuideButtonAvailable);

/// <summary>
/// Owns only the Guide overlay's navigation and focus state. Entry content is supplied by the dashboard so
/// the Guide mirrors whatever the presentation layer is currently showing.
/// </summary>
public sealed class GuideExperience
{
    private static readonly GuideTab[] Tabs = Enum.GetValues<GuideTab>();
    private int _tabIndex;
    private int _focus;

    public bool IsOpen { get; private set; }
    public GuideTab Tab => Tabs[_tabIndex];
    public bool GuideButtonAvailable { get; init; }
    public string? LastActivated { get; private set; }

    public void Open(GuideTab tab = GuideTab.Home)
    {
        IsOpen = true;
        _tabIndex = Math.Max(0, Array.IndexOf(Tabs, tab));
        _focus = 0;
    }

    public void Close() => IsOpen = false;

    /// <summary>Returns the activated entry, if the input confirmed an actionable row, so the host can react.</summary>
    public GuideEntry? Handle(InputButton input, IReadOnlyList<GuideEntry> entries)
    {
        if (!IsOpen) return null;
        if (input.HasFlag(InputButton.Back) || input.HasFlag(InputButton.QuickMenu)) { Close(); return null; }
        if (input.HasFlag(InputButton.Left)) { _tabIndex = (_tabIndex + Tabs.Length - 1) % Tabs.Length; _focus = 0; return null; }
        if (input.HasFlag(InputButton.Right)) { _tabIndex = (_tabIndex + 1) % Tabs.Length; _focus = 0; return null; }

        var max = Math.Max(0, entries.Count - 1);
        if (input.HasFlag(InputButton.Up)) _focus = Math.Max(0, _focus - 1);
        if (input.HasFlag(InputButton.Down)) _focus = Math.Min(max, _focus + 1);
        _focus = Math.Min(_focus, max);

        if (!input.HasFlag(InputButton.Confirm) || entries.Count == 0) return null;
        var entry = entries[Math.Clamp(_focus, 0, entries.Count - 1)];
        if (!entry.Actionable) return null;
        LastActivated = entry.Title;
        return entry;
    }

    public GuideFrame Frame(IReadOnlyList<GuideEntry> entries, string hint) =>
        new(IsOpen, Tab, _focus, entries, hint, GuideButtonAvailable);
}
