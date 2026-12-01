# Roadmap

Updated 2026-12-01 after native XSDK presentation integration.

## Discovery

The initial repository contained only a 13-byte `README.md`; there were no source files, XEX files, project files, build scripts, assets, controller code, graphics renderer, installer logic, TODOs, or SDK configuration. No Xbox 360 SDK/toolchain was found. On the latest verification pass, the active shell also had no discoverable .NET host/SDK, CMake, or C++ compiler.

## Completed foundation

- [x] Dependency-free solution, development executable, and regression test runner.
- [x] Safe XEX2 input inspection and modular patch-operation contracts.
- [x] Verified-copy operation with source backup, unique-output enforcement, integrity verification, progress and logs.
- [x] Dashboard navigation and quick-menu state model with keyboard fallback.
- [x] Cinematic installer state model with reduced-motion support, configurable timings, cancellation, and explicit simulation status.
- [x] Settings persistence and required project documentation.
- [x] Windows CI definition that builds and runs the dependency-free regression harness when a .NET SDK is available.
- [x] Separate C++ native-runtime core with adapter contracts, storage discovery, conservative XEX identification, caching, metadata/cover association, file-management boundary, plugin lifecycle, and native regression tests.
- [x] Controller-first PC dashboard host with an original Guide, library search/category/favorites presentation, explicit unavailable states, and keyboard fallback.
- [x] Xbox-oriented native frame loop with 720p design constraints, semantic controller input, renderer contract, frame-hitch clamping, and host regression coverage.
- [x] Native XSDK XEX bootstrap with bounded GPU rectangle batches, dark hero/tile rail, green focus ring, original Guide surface, XEX2 candidate inspection, safe launch confirmation, and title-local preferences.
- [x] Native XEX installer demonstration: blue setup surface, controller-selectable Install/Exit/About, a cancellable preparation/progress flow, and an explicit no-system-change disclosure.

## Next priorities

1. Run the pinned XSDK XEX build and validate the generated title on controlled RGH/JTAG hardware.
2. Map the whole portable `DashboardFrame`/`InstallerFrame` composition one-to-one with 360-safe fonts, texture budgets, and frame pacing.
3. Implement an `IStorageProvider`, secure persisted library cache, and supported controller adapter on documented target APIs.
4. Validate application launch behavior through a target-specific `IApplicationLauncher`; retain the fallback if Guide cannot be captured.
5. Add documented patch modules only against non-critical, version-locked fixtures with output verification.
6. Profile memory, allocations, rendering time, and input latency on target hardware.

## Explicitly not complete

There is a source-level native dashboard renderer and XEX build pipeline, but no physical-console verification, retail-dashboard replacement, real installation operation, complete content enumeration, or byte-mutating XEX patch module. These are intentionally not represented as complete.
