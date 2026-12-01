using RdkReloaded.Design;

namespace RdkReloaded.Experience;

public enum XboxInstallerSurface { Intro, Transition, Setup, Progress, Complete, About, Exited, Error }

/// <summary>
/// Immutable render data for a native installer adapter. All installation messaging stays explicitly simulated until
/// a target-owned operation adapter reports real, safe work; no presentation code can alter console system files.
/// </summary>
public readonly record struct XboxInstallerProjection(
    XboxInstallerSurface Surface,
    Xbox360InstallerLayout Layout,
    SetupChoice Focus,
    int ProgressPercent,
    string Status,
    bool CanCancel,
    bool IsSimulation,
    bool ReducedMotion,
    TransitionTone Tone,
    bool RequiresOperationAdapter)
{
    public bool ShowsSetupOptions => Surface == XboxInstallerSurface.Setup;
    public bool ShowsProgress => Surface == XboxInstallerSurface.Progress;
    public int FocusedSetupOptionIndex => (int)Focus;
}

public static class XboxInstallerPresentation
{
    public const int SetupOptionCount = 3;

    public static XboxInstallerProjection Project(InstallerFrame frame, int width = Xbox360Layout.ReferenceWidth, int height = Xbox360Layout.ReferenceHeight) =>
        new(
            SurfaceFor(frame.Stage),
            Xbox360Layout.CreateInstaller(width, height),
            NormalizeFocus(frame.Focus),
            Math.Clamp(frame.ProgressPercent, 0, 100),
            frame.Status,
            frame.CanCancel,
            frame.IsSimulation,
            frame.ReducedMotion,
            frame.Tone,
            frame.Stage is InstallerStage.Preparing or InstallerStage.Installing);

    /// <summary>Focus is limited to INSTALL, EXIT, and ABOUT. Input state changes remain owned by InstallerExperience.</summary>
    public static SetupChoice NormalizeFocus(SetupChoice focus) => Enum.IsDefined(focus) ? focus : SetupChoice.Install;

    private static XboxInstallerSurface SurfaceFor(InstallerStage stage) => stage switch
    {
        InstallerStage.Intro => XboxInstallerSurface.Intro,
        InstallerStage.VisualTransition or InstallerStage.DarkTransition => XboxInstallerSurface.Transition,
        InstallerStage.Setup => XboxInstallerSurface.Setup,
        InstallerStage.Preparing or InstallerStage.Installing => XboxInstallerSurface.Progress,
        InstallerStage.Complete => XboxInstallerSurface.Complete,
        InstallerStage.About => XboxInstallerSurface.About,
        InstallerStage.Exited => XboxInstallerSurface.Exited,
        _ => XboxInstallerSurface.Error
    };
}
