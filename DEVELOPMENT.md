# Development architecture

## Layers

`RdkReloaded.Core` is the portable domain layer. It intentionally has no UI toolkit, graphics library, controller package, or XEX parser dependency.

`native/` is a distinct C++ runtime core for a future Xbox 360 homebrew adapter. It has storage, discovery, XEX-signature inspection, library-cache, plugin and launcher contracts; it contains no .NET runtime dependency. See [native/README.md](native/README.md).

Native adapters own controller polling, rendering, system information, dashboard-only configuration persistence, storage enumeration and supported title launch. Core logic does not call undocumented console APIs or present unverified values as system facts.

| Component | Responsibility | Boundary |
| --- | --- | --- |
| `Patching/XexInspector` | Reads a bounded input, recognizes only `XEX2`, reports SHA-256. | Does not parse headers or offsets. |
| `Patching/PatchService` | Validates paths, backs up input, runs operations, verifies output, logs results. | Blocks output overwrite and common system executables. |
| `Patching/IPatchOperation` | Extension point for documented, reviewable patch modules. | Bundled `VerifiedCopyOperation` does not mutate bytes. |
| `Patching/PatcherSession` | Screen-facing selected file, info panel, output choice, operation, status and log state. | Still delegates every operation to `PatchService`. |
| `Experience` | Deterministic dashboard, installer, focus, quick-menu, and keyboard semantics. | A target renderer/input adapter consumes frames and actions. |
| `Settings` | JSON persistence via temporary-file replacement. | Platform storage can replace this adapter later. |

## UI contract

The target renderer should use a charcoal background, RDK green focus accent, compact status text, cards with a single clear focus ring, and optional soft shadow. Animations must obey `ReducedMotion`; avoid rapid alternation. `InstallerExperience` defaults to a six-second dark stage and exposes durations for development tests.

Input is semantic (`Up`, `Down`, `Confirm`, `Back`, `QuickMenu`) so the host maps arrows/WASD/Enter/Escape/Tab while a target adapter can map supported controller buttons. The Xbox Guide button is not assumed interceptable; `QuickMenu` is a supported fallback action.

The PC host is intentionally separate from the eventual XEX runtime. `pc-dashboard` is an interactive terminal shell that exercises the same dashboard state and semantic input model without falsely presenting a Windows/.NET executable as console code.

## Adding a real patch module

Only implement an `IPatchOperation` after obtaining reliable public technical documentation for the exact non-critical development fixture or executable format. The module must validate its supported revision, reject unexpected input, write only a new path, and supply a stronger verifier. Never use guessed offsets or patch boot/system executables.

## Test design

Tests create small disposable mock files with an `XEX2` signature. They exercise validation, backup, hash verification, overwrite blocking, installer cancellation, dashboard quick-menu behavior, disclosure, and settings round-tripping. They neither use nor modify any real XEX.
