using RdkReloaded.Experience;

static class BootExperienceTests
{
    public static (string Name, Func<Task> Execute)[] All =>
    [
        ("boot flashes black and white while ramping the fan", FlashesAndRamps),
        ("boot reduced motion removes white flashes", ReducedMotionSuppressesFlashes),
        ("boot skip jumps straight to the dashboard", SkipCompletes)
    ];

    static Task FlashesAndRamps()
    {
        var boot = new BootExperience
        {
            BlackoutDuration = TimeSpan.FromMilliseconds(100),
            FlashDuration = TimeSpan.FromMilliseconds(80),
            FlashCount = 2,
            LogoDuration = TimeSpan.FromMilliseconds(200),
            RevealDuration = TimeSpan.FromMilliseconds(100)
        };
        var lumas = new HashSet<byte>();
        var fan = new List<double>();
        var guard = 0;
        while (!boot.Complete && guard++ < 10000)
        {
            var frame = boot.Frame;
            lumas.Add(frame.BackgroundLuma);
            fan.Add(frame.FanPercent);
            boot.Update(TimeSpan.FromMilliseconds(10));
        }
        Assert(boot.Complete, "boot did not complete");
        Assert(lumas.Contains(0) && lumas.Contains(255), "boot did not alternate black and white");
        Assert(fan.Max() >= 99.9, "fan did not reach the full ramp");
        Assert(boot.Frame.FanRpm > 900, "fan RPM stayed flat");
        Assert(boot.Frame.FanSimulated, "fan must stay labelled simulated");
        return Task.CompletedTask;
    }

    static Task ReducedMotionSuppressesFlashes()
    {
        var boot = new BootExperience
        {
            ReducedMotion = true,
            BlackoutDuration = TimeSpan.FromMilliseconds(100),
            FlashDuration = TimeSpan.FromMilliseconds(80),
            FlashCount = 4,
            LogoDuration = TimeSpan.FromMilliseconds(200),
            RevealDuration = TimeSpan.FromMilliseconds(100)
        };
        var lumas = new HashSet<byte>();
        var guard = 0;
        while (!boot.Complete && guard++ < 10000)
        {
            lumas.Add(boot.Frame.BackgroundLuma);
            boot.Update(TimeSpan.FromMilliseconds(10));
        }
        Assert(boot.Complete, "reduced-motion boot did not complete");
        Assert(!lumas.Contains(255), "reduced motion must not flash white");
        return Task.CompletedTask;
    }

    static Task SkipCompletes()
    {
        var boot = new BootExperience();
        Assert(!boot.Complete, "boot should start incomplete");
        boot.Skip();
        Assert(boot.Complete && boot.Frame.Phase == BootPhase.Dashboard, "skip did not jump to the dashboard");
        return Task.CompletedTask;
    }

    static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
