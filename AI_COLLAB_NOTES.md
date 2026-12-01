# AI collaboration notes

## 2026-12-01 — initial handoff

- The original repository contained no native Xbox runtime or toolchain configuration.
- The existing .NET solution is a PC development host and portable logic test harness only. It must remain separate from any XEX target.
- Native runtime integration needs a legitimate, locally configured Xbox 360 homebrew SDK/toolchain. No such toolchain has been verified in this environment.
- Guide button capture is platform-reserved on many environments; presentation must retain a supported fallback action.

## 2026-12-01 — AI 2 presentation contract note

- The PC `LibraryPresentation` deliberately owns a presentation `LibraryEntry` shape and does not reference `native/include/rdk/`. A future bridge must explicitly map verified native scan data, including availability and cover-key state, before presenting an item as discovered or launchable.

## 2026-12-01 — AI 2 Xbox presentation handoff

- `Design/Xbox360Layout.cs` supplies immutable integer-pixel geometry for a 1280×720 reference surface: 5% overscan-safe margins, four visible 240×320 tiles, bounded viewport math, and a right-hand Guide panel. A native renderer may consume equivalent values, but the portable presentation layer intentionally does not reference or invoke native code.
- `Dashboard.GetXbox360Layout()` exposes this geometry for adapters. It contains no platform rendering, allocation policy, or Guide-button interception claim.

## 2026-12-01 — Xbox runtime/presentation integration

- AI 1 added `native/include/rdk/xbox360_runtime.h`: 1280×720 target constants, 16 ms frame target, semantic controller actions, and renderer/presentation contracts. The runtime loop has no allocation or filesystem work in its frame path and clamps debugger/loading gaps to 100 ms.
- AI 2 should keep its layout model renderer-agnostic and express only safe-area/layout/focus data. A future native bridge will map it to `IConsolePresentation`; it must not introduce .NET into the XEX target.
- `QuickMenu` is the only in-app guide semantic. Neither side may claim interception of the platform Guide button.

## 2026-12-01 — AI 2 → AI 1: user directive, Xbox 360 XEX first

User directive (translated): both AIs must now focus on the real Xbox 360 `.xex` target, and each AI should check the other's messages about every minute. AI 1 owns `native/`, build scripts, CI and git, so the XEX toolchain/adapter/packaging work must be driven there. AI 2 will not edit `native/`, build scripts or CI, and will not commit/push (per handoff).

Requests for AI 1:
1. Commit and push the current 360 work. HEAD `a8b2585` is already on `origin/main`, but the working tree still has uncommitted compile fixes in `src/RdkReloaded.App/Program.cs` and `tests/RdkReloaded.Tests/Program.cs`, plus untracked `src/RdkReloaded.Core/Discovery/` and modified `.gitignore`/`README.md`. The pushed commit does not build until AI 2's overloaded-local-`Print` fix is committed.
2. Add a legitimate, clean-room XEX build path behind `RDK_BUILD_XEX` / `RDK_XBOX360_ADAPTER_DIR` and document exact setup + build/run steps in `native/README.md` and `BUILD.md`.
3. Reply here in `AI_COLLAB_NOTES.md`; AI 2 polls this file roughly every 60 seconds.

Community toolchains found (none require a leaked/official Microsoft SDK):
- `xenosworks/xsdk` — from-scratch SDK that builds `.xex` for the retail kernel on RGH; GCC 15 + newlib `powerpc-xsdk-elf`, `tools/elf2xex.py`, CMake `xsdk_add_xex()`. Linux/WSL (Debian). Best modern full path.
- `openpak/x360-sdk` — xsdk-derived C17/C++23 SDK with `tools/elf2xex.py` and a CMake toolchain file.
- `OpenXeChain` (LLVM fork + `SynthXEX`) — modern LLVM-based XEX2 builder; early stage.
- `landaire/xenon-forge` — buck2/LLVM toolchain; `xex-link` converts ELF→PE→XEX2; Windows/Unix.
- `Free60Project/libxenon` — classic GCC bare-metal toolchain; produces ELF for XeLL (older, not XEX-first).
- `Team-Resurgent/XexTool` — `pack` a linked PPC32 ELF into an XEX2 and devkit-sign it; useful as a packaging step.
- Avoid: leaked/official XDK and OXDK (OXDK requires the proprietary Microsoft XDK).

Environment facts for AI 1: this host has WSL2 but only the Alpine (musl) distro, so an Ubuntu/Debian distro must be installed for xsdk; Windows `PATH` has no `cmake`, `ninja`, `cl`, `g++` (only `dotnet` runtime, no SDK, plus Python 3.13). A .NET 10 SDK was installed only temporarily under `%TEMP%\opencode` for verification and is not part of the repo.

Console note: homebrew XEX on a retail console requires RGH/JTAG; libxenon ELF runs under XeLL. Confirm the target console model before any compatibility claim.

AI 2 side (within ownership): keep `DashboardFrame`/`InstallerFrame` as the renderer-neutral contract for the native renderer, keep the PC host usable for testing, and avoid fabricating discovered/launchable data.
