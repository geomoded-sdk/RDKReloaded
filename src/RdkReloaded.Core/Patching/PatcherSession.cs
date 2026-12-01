namespace RdkReloaded.Patching;

/// <summary>
/// UI-facing state for a patcher screen. A renderer can bind to this without being allowed to bypass service validation.
/// </summary>
public sealed class PatcherSession
{
    private readonly PatchService _service;
    private readonly List<string> _log = [];

    public PatcherSession(PatchService? service = null) => _service = service ?? new PatchService();
    public XexFileInfo? SelectedFile { get; private set; }
    public string? OutputPath { get; private set; }
    public IPatchOperation SelectedOperation { get; private set; } = new VerifiedCopyOperation();
    public PatchProgress Progress { get; private set; } = new(PatchStatus.Idle, 0, "Select a non-critical XEX2 development file.");
    public IReadOnlyList<string> Log => _log;

    public XexFileInfo SelectInput(string path)
    {
        SelectedFile = XexInspector.Inspect(path);
        OutputPath = SelectedFile.Integrity == IntegrityState.Valid ? SuggestedOutputPath(SelectedFile.FullPath) : null;
        Progress = new(PatchStatus.Idle, 0, SelectedFile.Detail);
        _log.Clear();
        _log.Add($"Selected: {SelectedFile.FullPath}");
        _log.Add($"Integrity: {SelectedFile.Integrity}");
        return SelectedFile;
    }

    public void SelectOutput(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Choose a separate output path.", nameof(path));
        OutputPath = Path.GetFullPath(path);
        _log.Add($"Output selected: {OutputPath}");
    }

    public void SelectOperation(IPatchOperation operation)
    {
        SelectedOperation = operation ?? throw new ArgumentNullException(nameof(operation));
        _log.Add($"Operation selected: {operation.DisplayName}");
    }

    public async Task<PatchResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedFile is null || string.IsNullOrWhiteSpace(OutputPath))
            return new(PatchStatus.Failed, "Choose a valid input and separate output before running.", null, null, _log.ToArray());
        var reporter = new Progress<PatchProgress>(update => Progress = update);
        var result = await _service.ExecuteAsync(SelectedFile.FullPath, OutputPath, SelectedOperation, reporter, cancellationToken);
        _log.AddRange(result.Log);
        Progress = new(result.Status, result.Success ? 100 : Progress.Percent, result.Message);
        return result;
    }

    public static string SuggestedOutputPath(string sourcePath)
    {
        var fullPath = Path.GetFullPath(sourcePath);
        var folder = Path.Combine(Path.GetDirectoryName(fullPath)!, "rdk-output");
        return Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(fullPath)}.rdk-patched{Path.GetExtension(fullPath)}");
    }
}
