namespace RdkReloaded.Experience;

/// <summary>Truthful state for a library row. Signature verification is not a claim that a title can be launched.</summary>
public enum XboxLibraryResultState { Unavailable, Candidate, XexSignatureVerified }
public enum XboxLibrarySourceState { Unavailable, Scanning, Ready, Error }

public sealed record XboxLibraryResult(
    string Id,
    string Title,
    XboxLibraryResultState State,
    string Detail);

/// <summary>
/// Allocation-light renderer contract: it references a replacement-time snapshot and gives the renderer a bounded
/// visible window instead of rebuilding a per-frame list. Native code supplies data through a bridge; this type has
/// no native dependency.
/// </summary>
public sealed record XboxLibraryResultsFrame(
    XboxLibrarySourceState SourceState,
    int CandidateCount,
    int SelectedIndex,
    int FirstVisibleIndex,
    int VisibleCount,
    IReadOnlyList<XboxLibraryResult> Results,
    string Status);

public sealed class XboxLibraryResults
{
    public const int DefaultVisibleRows = 8;
    private XboxLibraryResult[] _results = [];
    private int _selectedIndex;
    private XboxLibrarySourceState _sourceState = XboxLibrarySourceState.Unavailable;
    private string _status = "No Xbox 360 storage discovery adapter is connected.";

    public XboxLibraryResultsFrame Frame
    {
        get
        {
            var visibleCount = Math.Min(DefaultVisibleRows, _results.Length);
            var first = Math.Max(0, Math.Min(_selectedIndex - visibleCount + 1, Math.Max(0, _results.Length - visibleCount)));
            return new(_sourceState, _results.Length, _selectedIndex, first, visibleCount, _results, _status);
        }
    }

    public void BeginScan(string status = "Scanning configured Xbox 360 storage locations…")
    {
        _sourceState = XboxLibrarySourceState.Scanning;
        _status = status;
    }

    public void SetUnavailable(string detail)
    {
        _results = [];
        _selectedIndex = 0;
        _sourceState = XboxLibrarySourceState.Unavailable;
        _status = string.IsNullOrWhiteSpace(detail) ? "Library discovery is unavailable." : detail;
    }

    public void SetError(string detail)
    {
        _results = [];
        _selectedIndex = 0;
        _sourceState = XboxLibrarySourceState.Error;
        _status = string.IsNullOrWhiteSpace(detail) ? "Library discovery failed." : detail;
    }

    public void ReplaceResults(IEnumerable<XboxLibraryResult> results, string status = "Scan complete. Candidates require target-specific launch validation.")
    {
        ArgumentNullException.ThrowIfNull(results);
        _results = results
            .Where(result => !string.IsNullOrWhiteSpace(result.Id))
            .GroupBy(result => result.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
        _selectedIndex = Math.Clamp(_selectedIndex, 0, Math.Max(0, _results.Length - 1));
        _sourceState = XboxLibrarySourceState.Ready;
        _status = status;
    }

    public bool MoveSelection(int delta)
    {
        if (_results.Length == 0 || delta == 0) return false;
        var previous = _selectedIndex;
        _selectedIndex = Math.Clamp(_selectedIndex + delta, 0, _results.Length - 1);
        return previous != _selectedIndex;
    }

    public XboxLibraryResult? SelectedResult => _results.Length == 0 ? null : _results[_selectedIndex];
}
