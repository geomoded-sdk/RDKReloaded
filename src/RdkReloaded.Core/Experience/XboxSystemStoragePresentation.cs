using RdkReloaded.Design;

namespace RdkReloaded.Experience;

public enum XboxDataState { Unavailable, Unverified, Verified }
public enum XboxStorageEntryKind { Directory, File }
public enum XboxStorageAction { None, ViewRequested, CopyRequested, MoveRequested, DeleteRequested, Blocked }

public sealed record XboxSystemInfoRow(string Label, string Value, XboxDataState State);
public sealed record XboxStorageRow(string Id, string Name, XboxStorageEntryKind Kind, long SizeBytes, XboxDataState State, bool IsProtected = false);

public readonly record struct XboxSystemStorageFrame(
    Xbox360SystemStorageLayout Layout,
    IReadOnlyList<XboxSystemInfoRow> SystemRows,
    XboxDataState SystemSourceState,
    IReadOnlyList<XboxStorageRow> StorageRows,
    XboxDataState StorageSourceState,
    int SelectedStorageIndex,
    int FirstVisibleStorageIndex,
    int VisibleStorageCount,
    XboxStorageAction LastAction,
    string Status);

/// <summary>
/// Read-only presentation state for system and storage views. It can request an intent, but never performs copy,
/// move, or deletion. A target-owned adapter must independently authorize every filesystem operation.
/// </summary>
public sealed class XboxSystemStoragePresentation
{
    private XboxSystemInfoRow[] _systemRows = [];
    private XboxStorageRow[] _storageRows = [];
    private XboxDataState _systemState = XboxDataState.Unavailable;
    private XboxDataState _storageState = XboxDataState.Unavailable;
    private int _selectedStorage;
    private XboxStorageAction _lastAction;
    private string _status = "No target system or storage adapter is connected.";

    public XboxSystemStorageFrame Frame(int width = Xbox360Layout.ReferenceWidth, int height = Xbox360Layout.ReferenceHeight)
    {
        var layout = Xbox360Layout.CreateSystemStorage(width, height);
        var visible = Math.Min(layout.VisibleRows, _storageRows.Length);
        var first = Math.Max(0, Math.Min(_selectedStorage - visible + 1, Math.Max(0, _storageRows.Length - visible)));
        return new(layout, _systemRows, _systemState, _storageRows, _storageState, _selectedStorage, first, visible, _lastAction, _status);
    }

    public void ReplaceSystemRows(IEnumerable<XboxSystemInfoRow> rows, XboxDataState state, string status)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _systemRows = rows.Take(10).ToArray();
        _systemState = state;
        _status = status;
    }

    public void ReplaceStorageRows(IEnumerable<XboxStorageRow> rows, XboxDataState state, string status)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _storageRows = rows.Where(row => !string.IsNullOrWhiteSpace(row.Id)).GroupBy(row => row.Id, StringComparer.OrdinalIgnoreCase).Select(group => group.First()).ToArray();
        _selectedStorage = Math.Clamp(_selectedStorage, 0, Math.Max(0, _storageRows.Length - 1));
        _storageState = state;
        _status = status;
    }

    public bool MoveStorageSelection(int delta)
    {
        if (_storageRows.Length == 0 || delta == 0) return false;
        var previous = _selectedStorage;
        _selectedStorage = Math.Clamp(_selectedStorage + delta, 0, _storageRows.Length - 1);
        return previous != _selectedStorage;
    }

    public XboxStorageAction RequestStorageAction(XboxStorageAction requested)
    {
        if (_storageRows.Length == 0) return Block("No storage entry is selected.");
        var selected = _storageRows[_selectedStorage];
        if (requested == XboxStorageAction.ViewRequested)
        {
            _lastAction = requested;
            _status = $"View requested for {selected.Name}; a target storage adapter must supply contents.";
            return _lastAction;
        }
        return Block($"{requested} for {selected.Name} was blocked. Presentation never executes destructive storage actions.");
    }

    private XboxStorageAction Block(string status)
    {
        _lastAction = XboxStorageAction.Blocked;
        _status = status;
        return _lastAction;
    }
}
