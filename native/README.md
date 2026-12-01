# Native Xbox 360 runtime boundary

`native/` is the C++ core intended to sit beneath a legitimate Xbox 360 homebrew adapter. It is deliberately separate from the PC .NET host in `src/`.

## Implemented core services

- `IStorageProvider`: adapter contract for enumerating supported storage roots and reading bounded file prefixes.
- `DiscoveryService`: configured/all-root scanning, `.xex` candidate filtering, `XEX2` signature identification, duplicate suppression, and cache save.
- `XexInspector`: conservative, four-byte signature inspection only. It does not parse headers or make launchability claims.
- `MetadataPipeline`: local metadata and cover-path association only. Missing metadata is explicitly marked missing; no fabricated online lookup is attempted.
- `IStorageFileManager`: target-controlled copy/move/remove contract for a storage browser; destructive actions are not implemented in the shared core.
- `Runtime`: connects discovery, library caching and plugins.
- `PluginRegistry`: explicit in-process plugin lifecycle registry; it does not dynamically load arbitrary code.
- `IApplicationLauncher`: a contract only. A target adapter must prove supported launch behavior before returning `Ready`.
- `ISystemInformationProvider` and `IConfigurationStore`: target-owned boundaries for verified system information and dashboard-only preferences. Neither exposes firmware/system-setting writes.
- `XboxRuntimeLoop`: a per-frame target loop with a 1280×720 layout target, semantic controller input, renderer lifecycle, 16 ms baseline timing and a 100 ms hitch clamp. See [xbox360/README.md](xbox360/README.md).

## Host verification

With CMake and a C++ compiler:

```powershell
cmake -S native -B build/native-host -DRDK_BUILD_TESTS=ON
cmake --build build/native-host --config Release
ctest --test-dir build/native-host --output-on-failure -C Release
```

## XEX build status

No Xbox 360 SDK or homebrew toolchain is bundled or was found locally. `-DRDK_BUILD_XEX=ON` therefore requires an explicit `RDK_XBOX360_ADAPTER_DIR` supplied by a verified, legitimate toolchain. That adapter owns target compiler flags, rendering/input/filesystem bindings and XEX packaging. This repository intentionally has no guessed SDK APIs, compiler paths, or claim of hardware compatibility.
