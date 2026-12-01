namespace RdkReloaded.Experience;

public enum LibraryContentKind { Game, Application, Tool, Unknown }
public sealed record LibraryEntry(string Id, string Title, LibraryContentKind Kind, string Category, bool IsFavorite, DateTimeOffset? LastUsedUtc, string Availability, string? CoverKey = null);
public sealed record LibraryFrame(string Query, string? Category, IReadOnlyList<string> Categories, IReadOnlyList<LibraryEntry> Entries, string EmptyMessage);

/// <summary>Presentation-only library model. A discovery service may replace entries; this class neither scans storage nor asserts launchability.</summary>
public sealed class LibraryPresentation
{
    private readonly List<LibraryEntry> _entries = [];
    private string _query = string.Empty;
    private string? _category;
    public LibraryPresentation(IEnumerable<LibraryEntry>? entries = null) => ReplaceEntries(entries ?? DefaultEntries());
    public LibraryFrame Frame => new(_query, _category, Categories(), FilteredEntries(), EmptyMessage());
    public void ReplaceEntries(IEnumerable<LibraryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries.Clear();
        _entries.AddRange(entries.Where(entry => !string.IsNullOrWhiteSpace(entry.Id)).GroupBy(entry => entry.Id, StringComparer.OrdinalIgnoreCase).Select(group => group.First()));
    }
    public void SetSearchQuery(string? query)
    {
        var value = (query ?? string.Empty).Trim();
        _query = value[..Math.Min(value.Length, 64)];
    }
    public void SetCategory(string? category) => _category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
    public bool ToggleFavorite(string id)
    {
        var index = _entries.FindIndex(entry => string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return false;
        _entries[index] = _entries[index] with { IsFavorite = !_entries[index].IsFavorite };
        return true;
    }
    private IReadOnlyList<string> Categories() => ["All", .. _entries.Select(entry => entry.Category).Where(category => !string.IsNullOrWhiteSpace(category)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(category => category, StringComparer.OrdinalIgnoreCase)];
    private IReadOnlyList<LibraryEntry> FilteredEntries() => _entries.Where(entry => _category is null || string.Equals(entry.Category, _category, StringComparison.OrdinalIgnoreCase)).Where(entry => string.IsNullOrEmpty(_query) || entry.Title.Contains(_query, StringComparison.OrdinalIgnoreCase) || entry.Category.Contains(_query, StringComparison.OrdinalIgnoreCase)).OrderByDescending(entry => entry.IsFavorite).ThenByDescending(entry => entry.LastUsedUtc).ThenBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase).ToArray();
    private string EmptyMessage() => _entries.Count == 0 ? "No library entries are available from the attached provider." : "No entries match the current search or category.";
    private static IEnumerable<LibraryEntry> DefaultEntries() => [new("host-welcome", "RDK Reloaded welcome", LibraryContentKind.Tool, "RDK", false, null, "Development host item — not a discovered Xbox title."), new("host-patcher", "XEX Patcher", LibraryContentKind.Tool, "RDK", false, null, "Development tool — launch is host-command based.")];
}
