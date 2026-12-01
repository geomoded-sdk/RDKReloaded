# AI 2 — presentation track handoff

Read `AI_WORK_OWNERSHIP.md` and `AI_COLLAB_NOTES.md` before making any changes.

## Your owned files

- `src/RdkReloaded.Core/Experience/`
- `src/RdkReloaded.Core/Design/`
- `src/RdkReloaded.App/`
- Presentation-focused tests in `tests/RdkReloaded.Tests/`
- UI-specific documentation sections only

Do not alter `native/`, build scripts, CI, discovery/storage/launch/system services, or shared architecture documents. Write cross-subsystem issues or API requests to `AI_COLLAB_NOTES.md` instead.

## Mission

Improve the PC development dashboard and its future-console presentation contract while preserving the host/XEX boundary:

1. Build Home, Library, Applications, Tools, Settings and System Information screen states from honest data contracts.
2. Build the original RDK Reloaded Guide: focus hierarchy, opening/closing behavior, Back handling, keyboard fallback, and no dead ends.
3. Improve the text-based PC dashboard host as a controller-first development surface; do not claim it is an Xbox XEX runtime.
4. Keep design tokens consistent: charcoal base, restrained RDK green focus, blue setup screen, reduced motion, readable focus state.
5. Consume optional data only through neutral contracts; unavailable discovery/launch data must visibly remain unavailable rather than fabricated.
6. Add regression tests for every new navigation state or interaction transition.

## Integration contract from AI 1

- Native runtime will expose `LibraryEntry`, `ScanReport`, `IApplicationLauncher`, `IStorageProvider`, and plugin contracts in `native/include/rdk/`.
- Do not include or link native target code from the .NET PC host.
- Current .NET `Dashboard` cards use mock/unavailable states. A future bridge must explicitly translate verified scan data before changing a card to “available.”
- The Xbox Guide button must never be assumed capturable. Keep `QuickMenu` mapped to supported semantic input and keyboard Tab on PC.

## Completion report

Report files changed, tests added, test/build results, and any new note in `AI_COLLAB_NOTES.md`. Do not commit, push, or modify another owner’s files.
