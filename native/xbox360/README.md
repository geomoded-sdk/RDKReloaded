# Xbox 360 adapter requirements

This directory intentionally contains no copied SDK headers, private APIs, or guessed calls. The standalone bootstrap now targets the clean-room `xenosworks/xsdk` toolchain; detailed setup is in [BUILD_WITH_XSDK.md](BUILD_WITH_XSDK.md). A later native dashboard adapter must provide the implementations required by `rdk/xbox360_runtime.h`:

- monotonic millisecond clock;
- controller polling mapped only to semantic actions (`Up`, `Down`, `Left`, `Right`, `Confirm`, `Back`, `QuickMenu`);
- 1280×720-safe renderer with begin/end frame, solid rectangles, and text;
- bounded texture/font asset management and a stable frame budget;
- documented storage enumeration/configuration and an honest application-launch adapter.

The platform-reserved Xbox Guide button must not be treated as capturable. Map `QuickMenu` to a supported in-app action if Guide interception is unavailable.

## Status

The generic runtime loop and its host regression test are implemented. The xsdk bootstrap is buildable when its external GCC/newlib toolchain is installed, but has not been compiled or hardware-tested in this workspace. No hardware support claim is made.
