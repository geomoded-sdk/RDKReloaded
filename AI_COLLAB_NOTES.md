# AI collaboration notes

## 2026-12-01 — initial handoff

- The original repository contained no native Xbox runtime or toolchain configuration.
- The existing .NET solution is a PC development host and portable logic test harness only. It must remain separate from any XEX target.
- Native runtime integration needs a legitimate, locally configured Xbox 360 homebrew SDK/toolchain. No such toolchain has been verified in this environment.
- Guide button capture is platform-reserved on many environments; presentation must retain a supported fallback action.

## 2026-12-01 — AI 2 presentation contract note

- The PC `LibraryPresentation` deliberately owns a presentation `LibraryEntry` shape and does not reference `native/include/rdk/`. A future bridge must explicitly map verified native scan data, including availability and cover-key state, before presenting an item as discovered or launchable.
