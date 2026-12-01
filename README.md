# RDK Reloaded

RDK Reloaded is an independent experimental, controller-first dashboard and installation experience for Xbox 360 homebrew research. It uses a dark, restrained visual language with a green RDK accent; it is inspired by modern console design, not an imitation of a Microsoft system UI.

> Xbox and Xbox Series X are trademarks of Microsoft. RDK Reloaded is not affiliated with or endorsed by Microsoft, and contains no proprietary system components.

## What is working today

- A dependency-free .NET 10 development host and self-contained test runner.
- A conservative XEX patcher foundation: input inspection, SHA-256 integrity data, explicit output selection, source backup, output verification, structured progress, cancellation and operation logs.
- `verified-copy`, the only bundled operation. It creates a separately verified XEX2 development copy and **does not alter executable bytes**.
- Installer state machine: intro, reduced-motion-aware visual transition, configurable dark transition, setup menu, cancellable simulated installation, and clear simulation disclosure.
- Controller-first dashboard state model with Home, Library, Applications, Tools, Settings, System Information, keyboard fallback, quick menu, and a hidden independent-project disclosure.
- Atomic JSON settings persistence.
- A native XSDK XEX presentation path with a 720p GPU rectangle renderer: charcoal navigation/hero/tile rail, green focus ring, original right-side Guide panel, controller polling, and bounded GPU memory.

## Quick start

See [BUILD.md](BUILD.md). On a host with the .NET 10 SDK:

```powershell
dotnet build RDKReloaded.sln -c Release
dotnet run --project tests/RdkReloaded.Tests -c Release
dotnet run --project src/RdkReloaded.App -- dashboard-demo
dotnet run --project src/RdkReloaded.App -- pc-dashboard
dotnet run --project src/RdkReloaded.App -- library-demo
dotnet run --project src/RdkReloaded.App -- patch .\sample.xex .\output\sample.dev.xex
```

The patch command only accepts a source with the `XEX2` signature, refuses an existing output or source overwrite, backs up the source, and verifies the generated output. It blocks common system executable names. See [LIMITATIONS.md](LIMITATIONS.md) before using it.

`scan <folder>` is the PC host’s real, read-only discovery command. It scans only paths you explicitly supply, recognizes XEX2 signatures, de-duplicates paths, and stores a local cache under `.rdk/`. Its output is always a candidate list—not a claim that a title is a game, installable, or launchable.

## Project layout

- `src/RdkReloaded.Core` — platform-neutral domain logic, patch safety framework, experience states, and settings.
- `src/RdkReloaded.App` — local development host/demonstration CLI.
- `tests/RdkReloaded.Tests` — no-package executable test runner and safe mock XEX fixtures.

The PC host remains a development foundation. The separate `native/xbox360` target is a clean-room XSDK development XEX for controlled RGH/JTAG testing, not a replacement for the retail dashboard or a claim of hardware compatibility.

## Commands

| Command | Purpose |
| --- | --- |
| `dashboard-demo` | Renders dashboard state transitions in the development console. |
| `pc-dashboard` | Runs a keyboard-controlled, controller-semantic PC dashboard host. |
| `library-demo` | Renders the PC presentation model for search, categories, favorites, and availability. |
| `scan <folder> [--refresh]` | Discovers XEX2 candidates in explicitly selected local folders; never launches them. |
| `installer-demo` | Renders a deterministic installer simulation. |
| `inspect <source>` | Displays the XEX patcher file-information panel and a safe output suggestion. |
| `patch <source> <output>` | Runs the safe verified-copy operation. |

Detailed architecture and execution notes: [DEVELOPMENT.md](DEVELOPMENT.md), [ROADMAP.md](ROADMAP.md), [LIMITATIONS.md](LIMITATIONS.md).
