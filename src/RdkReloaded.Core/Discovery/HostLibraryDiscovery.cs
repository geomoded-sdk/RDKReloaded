using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RdkReloaded.Discovery;

public sealed record DiscoveredExecutable(
    string Id,
    string FullPath,
    string DisplayName,
    long SizeBytes,
    DateTimeOffset LastWriteUtc,
    string Availability,
    string MetadataState);

public sealed record DiscoveryResult(
    IReadOnlyList<DiscoveredExecutable> Entries,
    IReadOnlyList<string> Messages,
    int FilesExamined,
    int InvalidCandidates,
    bool FromCache);

public sealed record DiscoveryCache(int SchemaVersion, IReadOnlyList<string> Locations, DateTimeOffset CreatedUtc, IReadOnlyList<DiscoveredExecutable> Entries);

/// <summary>
/// PC-only filesystem discovery. It scans only caller-selected locations, recognizes only XEX2 prefixes,
/// and reports candidates without treating them as launchable games or applications.
/// </summary>
public sealed class HostLibraryDiscovery
{
    private const int CacheSchemaVersion = 1;
    private static readonly byte[] Xex2Magic = "XEX2"u8.ToArray();

    public async Task<DiscoveryResult> LoadOrScanAsync(
        IEnumerable<string> locations,
        string cachePath,
        bool refresh = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(locations);
        var normalizedLocations = NormalizeLocations(locations);
        if (!refresh)
        {
            var cache = await LoadCacheAsync(cachePath, cancellationToken);
            if (cache is not null && cache.SchemaVersion == CacheSchemaVersion && cache.Locations.SequenceEqual(normalizedLocations, StringComparer.OrdinalIgnoreCase))
                return new DiscoveryResult(cache.Entries, ["Loaded cached discovery results. Use refresh to rescan selected locations."], 0, 0, true);
        }

        var result = Scan(normalizedLocations, cancellationToken);
        await SaveCacheAsync(cachePath, new DiscoveryCache(CacheSchemaVersion, normalizedLocations, DateTimeOffset.UtcNow, result.Entries), cancellationToken);
        return result;
    }

    public DiscoveryResult Scan(IEnumerable<string> locations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(locations);
        var messages = new List<string>();
        var entries = new List<DiscoveredExecutable>();
        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var examined = 0;
        var invalid = 0;
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };

        foreach (var location in NormalizeLocations(locations))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(location)) { messages.Add($"Skipped unavailable location: {location}"); continue; }
            try
            {
                foreach (var candidate in Directory.EnumerateFiles(location, "*.xex", options))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    examined++;
                    if (!TryReadXex2Prefix(candidate, out var error)) { invalid++; messages.Add($"Skipped {candidate}: {error}"); continue; }
                    var fullPath = Path.GetFullPath(candidate);
                    var id = StableId(fullPath);
                    if (!identities.Add(id)) continue;
                    var file = new FileInfo(fullPath);
                    entries.Add(new DiscoveredExecutable(id, fullPath, Path.GetFileNameWithoutExtension(fullPath), file.Length, file.LastWriteTimeUtc, "Candidate only — launch support unverified", "No metadata associated"));
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                messages.Add($"Could not scan {location}: {error.Message}");
            }
        }
        return new DiscoveryResult(entries.OrderBy(entry => entry.DisplayName, StringComparer.OrdinalIgnoreCase).ToArray(), messages, examined, invalid, false);
    }

    private static IReadOnlyList<string> NormalizeLocations(IEnumerable<string> locations) =>
        locations.Where(location => !string.IsNullOrWhiteSpace(location)).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(location => location, StringComparer.OrdinalIgnoreCase).ToArray();

    private static bool TryReadXex2Prefix(string path, out string error)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.SequentialScan);
            Span<byte> prefix = stackalloc byte[4];
            var count = stream.Read(prefix);
            if (count == prefix.Length && prefix.SequenceEqual(Xex2Magic)) { error = string.Empty; return true; }
            error = "XEX2 signature not found";
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error = exception.Message;
            return false;
        }
    }

    private static string StableId(string fullPath) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fullPath.ToUpperInvariant())));

    private static async Task<DiscoveryCache?> LoadCacheAsync(string cachePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(cachePath)) return null;
        try
        {
            await using var stream = File.OpenRead(cachePath);
            return await JsonSerializer.DeserializeAsync<DiscoveryCache>(stream, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static async Task SaveCacheAsync(string cachePath, DiscoveryCache cache, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(cachePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        var temporary = fullPath + ".tmp";
        await using (var stream = File.Create(temporary))
            await JsonSerializer.SerializeAsync(stream, cache, cancellationToken: cancellationToken);
        File.Move(temporary, fullPath, true);
    }
}
