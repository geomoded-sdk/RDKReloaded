namespace RdkReloaded.Patching;

public enum PatchStatus { Idle, Validating, BackingUp, Applying, Verifying, Succeeded, Failed, Cancelled }
public sealed record PatchProgress(PatchStatus Status, int Percent, string Message);
public sealed record PatchResult(PatchStatus Status, string Message, string? OutputPath, string? BackupPath, IReadOnlyList<string> Log)
{
    public bool Success => Status == PatchStatus.Succeeded;
}

public interface IPatchOperation
{
    string Id { get; }
    string DisplayName { get; }
    string SafetyNotice { get; }
    bool CanApply(XexFileInfo file, out string reason);
    Task ApplyAsync(string sourcePath, string outputPath, IProgress<PatchProgress>? progress, CancellationToken cancellationToken);
}

/// <summary>A safe baseline operation. It produces an independently verified development copy and never edits binary structures.</summary>
public sealed class VerifiedCopyOperation : IPatchOperation
{
    public string Id => "verified-copy";
    public string DisplayName => "Verified development copy";
    public string SafetyNotice => "Copies only; no executable bytes are patched. Use this until a documented patch module is supplied.";

    public bool CanApply(XexFileInfo file, out string reason)
    {
        reason = file.CanSafelyProcess ? string.Empty : file.Detail;
        return file.CanSafelyProcess;
    }

    public async Task ApplyAsync(string sourcePath, string outputPath, IProgress<PatchProgress>? progress, CancellationToken cancellationToken)
    {
        await using var input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.SequentialScan);
        await using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024, FileOptions.SequentialScan);
        var buffer = new byte[64 * 1024];
        long copied = 0;
        int count;
        while ((count = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
            copied += count;
            progress?.Report(new PatchProgress(PatchStatus.Applying, (int)(copied * 100 / input.Length), "Writing separate development output…"));
        }
    }
}
