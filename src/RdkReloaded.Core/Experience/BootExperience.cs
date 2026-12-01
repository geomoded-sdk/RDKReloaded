namespace RdkReloaded.Experience;

public enum BootPhase { Blackout, FlashOn, FlashOff, Logo, Reveal, Dashboard }

/// <summary>
/// Renderer-neutral boot frame: background luminance (0 black, 255 white), fan ramp as a percentage plus a
/// simulated RPM readout, and the short status line. The fan values are cosmetic unless a native adapter confirms a
/// hardware fan path; no homebrew target may claim real fan control without that adapter.
/// </summary>
public sealed record BootFrame(
    BootPhase Phase,
    byte BackgroundLuma,
    string Headline,
    string Status,
    double FanPercent,
    int FanRpm,
    bool FanSimulated,
    bool ReducedMotion,
    bool Complete);

/// <summary>
/// The black/white power-on flash with a simultaneous fan ramp. Flash frequency is deliberately capped at about
/// 3 Hz, and <see cref="ReducedMotion"/> removes the white flashes entirely for photosensitivity.
/// </summary>
public sealed class BootExperience
{
    public TimeSpan BlackoutDuration { get; init; } = TimeSpan.FromMilliseconds(240);
    public TimeSpan FlashDuration { get; init; } = TimeSpan.FromMilliseconds(160);
    public int FlashCount { get; init; } = 3;
    public TimeSpan LogoDuration { get; init; } = TimeSpan.FromMilliseconds(900);
    public TimeSpan RevealDuration { get; init; } = TimeSpan.FromMilliseconds(360);
    public bool ReducedMotion { get; set; }

    public TimeSpan Elapsed { get; private set; }

    public TimeSpan FlashDurationTotal => FlashDuration * 2 * FlashCount;

    public TimeSpan TotalDuration =>
        BlackoutDuration + (ReducedMotion ? TimeSpan.Zero : FlashDurationTotal) + LogoDuration + RevealDuration;

    public bool Complete => Elapsed >= TotalDuration;

    public BootFrame Frame => BuildFrame();

    public void Update(TimeSpan delta)
    {
        if (delta <= TimeSpan.Zero) return;
        var next = Elapsed + delta;
        Elapsed = next >= TotalDuration ? TotalDuration : next;
    }

    public void Reset() => Elapsed = TimeSpan.Zero;

    public void Skip() => Elapsed = TotalDuration;

    private BootFrame BuildFrame()
    {
        var flashStart = BlackoutDuration;
        var flashes = ReducedMotion ? TimeSpan.Zero : FlashDurationTotal;
        var logoStart = flashStart + flashes;
        var revealStart = logoStart + LogoDuration;

        BootPhase phase;
        byte luma;
        string status;
        double fan;

        if (Elapsed >= TotalDuration)
        {
            phase = BootPhase.Dashboard;
            luma = 0;
            status = "READY";
            fan = 45;
        }
        else if (Elapsed < BlackoutDuration)
        {
            phase = BootPhase.Blackout;
            luma = 0;
            status = "POWER ON SELF TEST";
            fan = 6 + 14 * Ratio(Elapsed, BlackoutDuration);
        }
        else if (Elapsed < logoStart)
        {
            var offset = Elapsed - BlackoutDuration;
            var pair = FlashDuration * 2;
            var index = (int)(offset.Ticks / pair.Ticks);
            var inner = offset - pair * index;
            var on = inner < FlashDuration;
            phase = on ? BootPhase.FlashOn : BootPhase.FlashOff;
            luma = on ? (byte)255 : (byte)0;
            fan = 20 + 80 * Ratio(offset, flashes);
            status = $"FAN RAMP {fan:0}%";
        }
        else if (Elapsed < revealStart)
        {
            phase = BootPhase.Logo;
            luma = 0;
            status = "LOADING DASHBOARD";
            fan = 100;
        }
        else
        {
            phase = BootPhase.Reveal;
            luma = 0;
            status = "READY";
            fan = 100 - 55 * Ratio(Elapsed - revealStart, RevealDuration);
        }

        fan = Math.Clamp(fan, 0, 100);
        var rpm = (int)Math.Round(900 + fan * 44);
        return new BootFrame(phase, luma, "RDK RELOADED", status, fan, rpm, FanSimulated: true, ReducedMotion, Elapsed >= TotalDuration);
    }

    private static double Ratio(TimeSpan elapsed, TimeSpan duration) =>
        duration <= TimeSpan.Zero ? 1 : Math.Clamp(elapsed.TotalMilliseconds / duration.TotalMilliseconds, 0, 1);
}
