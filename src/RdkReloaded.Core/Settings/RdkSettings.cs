using System.Text.Json;

namespace RdkReloaded.Settings;

public sealed record RdkSettings(bool ReducedMotion = false, int AnimationIntensity = 100, bool UiSounds = false, string Appearance = "charcoal");

public static class SettingsStore
{
    public static async Task<RdkSettings> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path)) return new RdkSettings();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<RdkSettings>(stream, cancellationToken: cancellationToken) ?? new RdkSettings();
    }
    public static async Task SaveAsync(string path, RdkSettings settings, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".{Path.GetFileName(path)}.tmp");
        await using (var stream = File.Create(temporary))
            await JsonSerializer.SerializeAsync(stream, settings, cancellationToken: cancellationToken);
        File.Move(temporary, path, true);
    }
}
