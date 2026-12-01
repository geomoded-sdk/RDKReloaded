# Build

## Host development build

Required: .NET SDK 10.0 or later. No NuGet packages, native SDKs, or online restore are required.

```powershell
dotnet --info
dotnet build RDKReloaded.sln -c Release
dotnet run --project tests/RdkReloaded.Tests -c Release
```

The tests are an executable test harness rather than `dotnet test`; this deliberately keeps the base project dependency-free.
The repository also includes a Windows GitHub Actions verification workflow that installs the .NET 10 SDK, builds Release, and runs the same harness.

If a temporary/local SDK causes analyzer or worker contention, use the isolated verifier (this does not change CI policy):

```powershell
$env:RDK_DOTNET = 'C:\path\to\dotnet.exe'
./scripts/verify-dotnet-isolated.ps1 -Configuration Release
```

Run the demos:

```powershell
dotnet run --project src/RdkReloaded.App -- dashboard-demo
dotnet run --project src/RdkReloaded.App -- installer-demo
./scripts/verify.ps1
```

## Xbox 360 build status

`native/xbox360` is a clean-room XSDK target. It owns an XEX entry point, supported controller polling, bounded XEX2 discovery, dashboard-only preferences, text rendering, and a GPU rectangle renderer for the dark hero/tile/Guide composition. The XEX build is automated in the `xex` GitHub Actions workflow; local target compilation still requires the XSDK Linux/WSL toolchain described below. No physical-console run has been verified, so this is not a compatibility claim.

The native renderer vendors a small MIT-licensed, generated XSDK flat-color shader container so normal XEX builds do not require a host GLSL compiler. See `THIRD_PARTY_NOTICES.md`. Keep the source-overwrite protection and documented-XEX-only policy intact. Do not point the development host at console system partitions.

The C++ native-core host tests can be built independently when CMake and a C++ compiler are installed; commands and the explicit XEX-adapter gate are in [native/README.md](native/README.md).

```powershell
./scripts/verify-native.ps1 -Configuration Release
```

The native test suite includes an Xbox-runtime-loop regression target. It validates semantic controller delivery, a 16 ms initial frame budget, 100 ms hitch clamping, and balanced renderer frames without requiring Xbox SDK headers.

For the actual clean-room XEX bootstrap, follow [native/xbox360/BUILD_WITH_XSDK.md](native/xbox360/BUILD_WITH_XSDK.md). It uses `xenosworks/xsdk` in Linux/WSL and produces a standalone development title for controlled RGH/JTAG testing; it is not a retail-dashboard replacement.

## Current local verification status

On 2026-12-01 the isolated .NET 10 verifier built and executed the full regression harness successfully. The local machine has no discoverable XSDK PowerPC toolchain, so the native XEX build is delegated to the pinned GitHub Actions XSDK workflow. The host-native C++ checks still require CMake and a C++ compiler on `PATH`.
