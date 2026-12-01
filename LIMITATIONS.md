# Limitations and safety policy

## XEX operations

- The project recognizes the four-byte `XEX2` signature only. It does not parse XEX structures, infer versions, decode encryption, or use offsets.
- The bundled operation is a verified copy, not a binary patch. It is safe for disposable development fixtures but is not a substitute for format-aware tooling.
- Existing output paths and source-output equality are rejected. The source is copied to `rdk-backups` before an operation.
- Names associated with common critical system executables (`xboxkrnl.exe`, `dash.xex`, `xam.xex`) are blocked. This is defense in depth, not a guarantee that every system file can be identified.
- Never use this software on system boot/dashboard files or any executable you cannot safely restore. It does not bypass signatures, security, encryption, or platform protections.

## Installation

The installer is a clearly labelled state-machine simulation. It never changes firmware, dashboard files, console settings, screen brightness, or hardware color configuration. Its progress represents simulated preparation phases, not a successful real console installation.

## Console status

No console SDK, target XEX, graphics layer, or input API was present. The local development host cannot prove Xbox 360 compatibility. There is no claim that the Xbox Guide button can be intercepted; the quick menu has a portable fallback semantic/action.

## UX and accessibility

Reduced motion shortens the visual transition. The experience avoids rapid flashes and uses a static/loading dark phase. A production renderer still needs contrast validation, legible target fonts, and target-hardware performance validation.
