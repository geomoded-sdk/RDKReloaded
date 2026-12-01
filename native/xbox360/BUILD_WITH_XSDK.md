# Building the RDK Reloaded XEX with xsdk

The native title uses the public, from-scratch [xenosworks/xsdk](https://github.com/xenosworks/xsdk) toolchain. It is not built with the Microsoft XDK and this repository does not vendor a toolchain.

## Prerequisites

- Linux or WSL Debian/Ubuntu environment supported by xsdk.
- xsdk cloned and built according to its `docs/GETTING_STARTED.md`; its GCC/newlib toolchain installs as `powerpc-xsdk-elf` (default prefix: `~/xsdk-gcc`).
- CMake, Ninja, Python 3 and the xsdk build prerequisites documented upstream.
- An RGH/JTAG console for hardware testing. This target is not claimed to run on an unmodified retail console.

## Configure and build

Run from the repository root inside the Linux environment:

```bash
cmake -S native/xbox360 -B build/xbox360 -G Ninja \
  -DCMAKE_TOOLCHAIN_FILE="$HOME/xsdk/cmake/xsdk.cmake" \
  -DXSDK_TOOLCHAIN="$HOME/xsdk-gcc"
cmake --build build/xbox360
```

The resulting `build/xbox360/rdk_reloaded_xex.xex` is the minimal native bootstrap. It opens a vblank-paced 720p charcoal RDK surface with a bitmap-font header/status, polls the supported first controller, and exits with Back. Selecting **LIBRARY** triggers a bounded, read-only scan of `game:/`; only files carrying an `XEX2` prefix are counted, and none are launched or patched. It is not yet the full dashboard; its purpose is to prove the title lifecycle before broader storage and library adapters are enabled.

### Additional scan locations

The scanner always checks `game:/` and optionally reads `game:/rdk-reloaded-scan.cfg`. Add up to eight explicit roots, one per line, using `scan=`. The paths use xsdk's documented drive names and are read-only:

```ini
# Examples; only configure locations you intend to scan.
scan=hdd:/Games
scan=usb0:/RDKLibrary
```

Missing drives/paths are skipped. The current bootstrap limits recursion to eight levels, directory entries to 4,096, and retained candidates to 64, so it remains bounded on console hardware. A later background scanner can replace this explicit foreground development scan after target profiling.

### Dashboard preferences

Selecting **SETTINGS** then pressing **A** toggles the dashboard-owned reduced-motion preference. It is saved as `game:/rdk-reloaded.cfg` through a temporary file and rename. The file holds only RDK Reloaded UI preferences; it never modifies a console, firmware, display, or account setting.

Selecting **SYSTEM** then pressing **A** displays the xsdk-reported console language/country and available `game:/` capacity. A missing/unavailable mount is explicitly reported as unavailable; no firmware, thermal, account, or proprietary system value is queried.

## Launch safety

The XEX contains a verified xsdk launch adapter, but the current UI does **not** invoke it. The adapter accepts only a selected discovery candidate after an explicit confirmation flow is implemented, blocks common critical system executable names, and uses `xsdk_launch()` with no launch data. It is deliberately dormant until controller confirmation, return-path handling and target-console validation are added.

## Verification path

1. Inspect the build output and the title log generated beside the XEX.
2. Smoke test in Xenia Canary only as an early crash check when appropriate.
3. Copy the XEX to a controlled RGH/JTAG development console, launch it manually, and read its log.
4. Record device, dashboard/kernel environment, controller connection and results before declaring hardware support.

Do not deploy this to system dashboard/boot locations. It is a standalone development title.
