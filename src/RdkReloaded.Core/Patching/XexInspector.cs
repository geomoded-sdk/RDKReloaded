using System.Security.Cryptography;

namespace RdkReloaded.Patching;

public enum IntegrityState { Valid, Missing, Empty, UnrecognizedHeader, ReadError }

public sealed record XexFileInfo(
    string FullPath,
    long SizeBytes,
    DateTimeOffset LastWriteUtc,
    string Sha256,
    IntegrityState Integrity,
    string Detail)
{
    public bool CanSafelyProcess => Integrity == IntegrityState.Valid;
}

/// <summary>Conservative inspector: it identifies the documented XEX2 signature only; it does not parse or trust offsets.</summary>
public static class XexInspector
{
    private static readonly byte[] Xex2Magic = "XEX2"u8.ToArray();
    private const long MaximumInputBytes = 8L * 1024 * 1024 * 1024;

    public static XexFileInfo Inspect(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Invalid(path, IntegrityState.Missing, "No input file was selected.");
        if (!File.Exists(path))
            return Invalid(path, IntegrityState.Missing, "The selected input file does not exist.");

        try
        {
            var file = new FileInfo(path);
            if (file.Length == 0)
                return Invalid(path, IntegrityState.Empty, "The input is empty.");
            if (file.Length > MaximumInputBytes)
                return Invalid(path, IntegrityState.ReadError, "The input exceeds the 8 GiB safety limit.");

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.SequentialScan);
            Span<byte> header = stackalloc byte[4];
            var read = stream.Read(header);
            stream.Position = 0;
            var hash = Convert.ToHexString(SHA256.HashData(stream));
            var integrity = read == 4 && header.SequenceEqual(Xex2Magic) ? IntegrityState.Valid : IntegrityState.UnrecognizedHeader;
            var detail = integrity == IntegrityState.Valid
                ? "XEX2 signature recognized. No executable internals were parsed."
                : "The file is readable but does not expose the XEX2 signature at byte 0.";
            return new XexFileInfo(Path.GetFullPath(path), file.Length, file.LastWriteTimeUtc, hash, integrity, detail);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or CryptographicException)
        {
            return Invalid(path, IntegrityState.ReadError, error.Message);
        }
    }

    private static XexFileInfo Invalid(string path, IntegrityState state, string detail) =>
        new(SafeFullPath(path), 0, DateTimeOffset.MinValue, string.Empty, state, detail);

    private static string SafeFullPath(string? path)
    {
        try { return Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "." : path); }
        catch (Exception) { return path ?? string.Empty; }
    }
}
