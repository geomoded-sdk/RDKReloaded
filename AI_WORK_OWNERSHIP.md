# AI work ownership

This document prevents concurrent work from crossing subsystem boundaries.

| Owner | May change | Must not change |
| --- | --- | --- |
| AI 1 — runtime/infrastructure | `native/`, `src/RdkReloaded.Core/Discovery/`, `src/RdkReloaded.Core/Launch/`, `src/RdkReloaded.Core/System/`, build scripts, native build documentation | Dashboard/Guide presentation and interaction files owned by AI 2 |
| AI 2 — presentation | `src/RdkReloaded.Core/Experience/`, `src/RdkReloaded.Core/Design/`, `src/RdkReloaded.App/`, presentation tests and UI documentation | Native runtime, discovery, launch, system services, build infrastructure |
| Lead | Shared contracts, documentation reconciliation, CI, integration testing, Git operations | Do not rewrite active owner files without recording a handoff |

Cross-subsystem defects, API requests, and integration assumptions go in `AI_COLLAB_NOTES.md`. Each owner must preserve host/native separation and must not represent a stub as tested Xbox 360 support.
