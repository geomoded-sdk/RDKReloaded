using RdkReloaded.Design;

namespace RdkReloaded.Experience;

public enum InstallerStage { Intro, VisualTransition, DarkTransition, Setup, Preparing, Installing, Complete, About, Exited, Error }
public enum SetupChoice { Install, Exit, About }
public enum TransitionTone { None, Black, White }
public sealed record InstallerFrame(InstallerStage Stage, SetupChoice Focus, int ProgressPercent, string Status, bool CanCancel, bool IsSimulation, TransitionTone Tone, bool ReducedMotion);

public sealed class InstallerExperience
{
    private TimeSpan _elapsed;
    private SetupChoice _focus;
    public InstallerStage Stage { get; private set; } = InstallerStage.Intro;
    public TimeSpan VisualTransitionDuration { get; init; } = TimeSpan.FromSeconds(2);
    public TimeSpan DarkTransitionDuration { get; init; } = TimeSpan.FromSeconds(6);
    public TimeSpan PreparationDuration { get; init; } = TimeSpan.FromSeconds(2);
    public bool ReducedMotion { get; set; }

    public InstallerFrame Frame => new(Stage, _focus, InstallationProgress(), Status(), Stage is InstallerStage.Preparing or InstallerStage.Installing, true, Tone(), ReducedMotion);

    public void Update(TimeSpan elapsed)
    {
        _elapsed += elapsed;
        var duration = Stage switch
        {
            InstallerStage.VisualTransition => DesignTokens.AnimationDuration(ReducedMotion, VisualTransitionDuration),
            InstallerStage.DarkTransition => DarkTransitionDuration,
            InstallerStage.Preparing => PreparationDuration,
            InstallerStage.Installing => TimeSpan.FromSeconds(8),
            _ => Timeout.InfiniteTimeSpan
        };
        if (_elapsed < duration) return;
        _elapsed = TimeSpan.Zero;
        Stage = Stage switch
        {
            InstallerStage.VisualTransition => InstallerStage.DarkTransition,
            InstallerStage.DarkTransition => InstallerStage.Setup,
            InstallerStage.Preparing => InstallerStage.Installing,
            InstallerStage.Installing => InstallerStage.Complete,
            _ => Stage
        };
    }

    public void Handle(InputButton input)
    {
        if (input.HasFlag(InputButton.Cancel) && (Stage is InstallerStage.Preparing or InstallerStage.Installing)) { Stage = InstallerStage.Setup; _elapsed = TimeSpan.Zero; return; }
        if (Stage == InstallerStage.Intro && input.HasFlag(InputButton.Confirm)) { Stage = InstallerStage.VisualTransition; _elapsed = TimeSpan.Zero; return; }
        if (Stage == InstallerStage.About && (input.HasFlag(InputButton.Back) || input.HasFlag(InputButton.Confirm))) { Stage = InstallerStage.Setup; return; }
        if (Stage != InstallerStage.Setup) return;
        if (input.HasFlag(InputButton.Up)) _focus = (SetupChoice)(((int)_focus + 2) % 3);
        if (input.HasFlag(InputButton.Down)) _focus = (SetupChoice)(((int)_focus + 1) % 3);
        if (!input.HasFlag(InputButton.Confirm)) return;
        Stage = _focus switch
        {
            SetupChoice.Install => InstallerStage.Preparing,
            SetupChoice.Exit => InstallerStage.Exited,
            SetupChoice.About => InstallerStage.About,
            _ => InstallerStage.Error
        };
        _elapsed = TimeSpan.Zero;
    }

    private int InstallationProgress() => Stage switch
    {
        InstallerStage.Preparing => PreparationDuration <= TimeSpan.Zero ? 12 : (int)Math.Min(12, _elapsed.TotalMilliseconds * 12 / PreparationDuration.TotalMilliseconds),
        InstallerStage.Installing => 12 + (int)Math.Min(88, _elapsed.TotalMilliseconds * 88 / TimeSpan.FromSeconds(8).TotalMilliseconds),
        InstallerStage.Complete => 100,
        _ => 0
    };
    private TransitionTone Tone() => Stage switch
    {
        InstallerStage.DarkTransition => TransitionTone.Black,
        InstallerStage.VisualTransition when ReducedMotion => TransitionTone.Black,
        // A two-Hz cadence is intentionally slow; target renderers must not add flashes.
        InstallerStage.VisualTransition => ((int)(_elapsed.TotalMilliseconds / DesignTokens.TransitionCadenceMilliseconds) % 2 == 0) ? TransitionTone.Black : TransitionTone.White,
        _ => TransitionTone.None
    };
    private string Status() => Stage switch
    {
        InstallerStage.Intro => "Press A / Enter to begin the RDK Reloaded installer.",
        InstallerStage.VisualTransition => "Preparing the installation experience…",
        InstallerStage.DarkTransition => "Loading RDK Reloaded…",
        InstallerStage.Setup => "Select an option. This is an RDK Reloaded installation simulation.",
        InstallerStage.Preparing => "Preparing safe local installation tasks…",
        InstallerStage.Installing => "Simulating installation tasks — no system files are modified.",
        InstallerStage.Complete => "Simulation complete. Press Back to return to the dashboard.",
        InstallerStage.About => "Independent experimental software. Not affiliated with Microsoft.",
        InstallerStage.Exited => "Installer exited.",
        _ => "An unexpected installer state was reached."
    };
}
