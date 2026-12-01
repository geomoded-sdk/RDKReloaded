using System.Security.Cryptography;

namespace RdkReloaded.Patching;

public sealed class PatchService
{
    private const string BackupFolderName = "rdk-backups";

    public async Task<PatchResult> ExecuteAsync(
        string sourcePath, string outputPath, IPatchOperation operation, IProgress<PatchProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var log = new List<string>();
        string? createdOutput = null;
        string? createdBackup = null;
        try
        {
            progress?.Report(new(PatchStatus.Validating, 2, "Inspecting input…"));
            var input = XexInspector.Inspect(sourcePath);
            Log(log, input.Detail);
            if (!operation.CanApply(input, out var reason))
                return Failed(reason, log);

            var source = Path.GetFullPath(sourcePath);
            var output = Path.GetFullPath(outputPath);
            if (PathsEqual(source, output))
                return Failed("Output must be a separate destination; source overwrites are blocked.", log);
            if (File.Exists(output))
                return Failed("Output already exists. Choose a new destination; overwrites are blocked.", log);
            if (IsCriticalSystemPath(source) || IsCriticalSystemPath(output))
                return Failed("Critical system executable paths are blocked by policy.", log);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);

            progress?.Report(new(PatchStatus.BackingUp, 8, "Creating source backup…"));
            createdBackup = CreateBackup(source);
            var backupInfo = XexInspector.Inspect(createdBackup);
            if (!backupInfo.CanSafelyProcess || !string.Equals(input.Sha256, backupInfo.Sha256, StringComparison.Ordinal))
                return Failed("Backup verification failed; output was not created.", log, null, createdBackup);
            Log(log, $"Backup created: {createdBackup}");
            progress?.Report(new(PatchStatus.Applying, 12, operation.DisplayName));
            createdOutput = output;
            await operation.ApplyAsync(source, output, progress, cancellationToken);

            progress?.Report(new(PatchStatus.Verifying, 96, "Verifying output…"));
            var resultInfo = XexInspector.Inspect(output);
            if (!resultInfo.CanSafelyProcess)
                return Failed($"Output verification failed: {resultInfo.Detail}", log, output, createdBackup);
            if (operation is VerifiedCopyOperation && !string.Equals(input.Sha256, resultInfo.Sha256, StringComparison.Ordinal))
                return Failed("Output verification failed: verified-copy hash mismatch.", log, output, createdBackup);
            Log(log, $"Output SHA-256: {resultInfo.Sha256}");
            progress?.Report(new(PatchStatus.Succeeded, 100, "Complete. Output was verified."));
            return new(PatchStatus.Succeeded, "Operation completed and output was verified.", output, createdBackup, log);
        }
        catch (OperationCanceledException)
        {
            progress?.Report(new(PatchStatus.Cancelled, 0, "Operation cancelled."));
            return new(PatchStatus.Cancelled, "Operation cancelled. Any partial output is preserved for review and is not trusted.", createdOutput is not null && File.Exists(createdOutput) ? createdOutput : null, createdBackup, log);
        }
        catch (Exception error)
        {
            Log(log, error.Message);
            return Failed($"Operation failed safely: {error.Message}", log, createdOutput is not null && File.Exists(createdOutput) ? createdOutput : null, createdBackup);
        }
    }

    private static PatchResult Failed(string message, IReadOnlyList<string> log, string? output = null, string? backup = null) =>
        new(PatchStatus.Failed, message, output, backup, log);
    private static bool PathsEqual(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    private static bool IsCriticalSystemPath(string path)
    {
        var name = Path.GetFileName(path);
        return name.Equals("xboxkrnl.exe", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("dash.xex", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("xam.xex", StringComparison.OrdinalIgnoreCase);
    }
    private static string CreateBackup(string source)
    {
        var folder = Path.Combine(Path.GetDirectoryName(source)!, BackupFolderName);
        Directory.CreateDirectory(folder);
        var backup = Path.Combine(folder, $"{Path.GetFileName(source)}.{DateTime.UtcNow:yyyyMMddHHmmssfff}.bak");
        File.Copy(source, backup, false);
        return backup;
    }
    private static void Log(ICollection<string> log, string message) => log.Add($"{DateTimeOffset.UtcNow:O} {message}");
}
