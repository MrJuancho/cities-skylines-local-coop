# Implementation Plan: Two-Player Local Co-Op for Cities: Skylines

**Branch**: `001-two-player-local-coop` | **Date**: 2026-12-13 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-two-player-local-coop/spec.md`

## Summary

Deliver a 2-player local cooperative mode for *Cities: Skylines (2015)* combining:
1. A **Nucleus Co-Op Handler (`handler/`)** authored in strict TypeScript and bundled to a single
   ES5 `.js` file (`dist/CitiesSkylines_LocalCoop.js`) that launches strictly 2 isolated instances
   of `Cities.exe` (bypassing the Paradox Launcher), manages 1-monitor split-screen and 2-monitor
   layouts, configures ProtoInput (dual KB+M and optional XInput isolation without Steam Input),
   isolates Player 1's persistent co-op saves and curated local mods (`--noWorkshop` by default),
   and writes a versioned per-instance **Co-Op Session Manifest**.
2. A **C# Companion Mod (`mod/`)** structured with a pure, framework-independent `.NET` core
   library (`CoopBridge.Core`) and a thin Unity/CS1/Harmony Humble Object assembly
   (`CoopBridge.Mod`) that validates the manifest, auto-hosts CSM on `127.0.0.1:<port>` when Player
   1 loads a city, provides a one-click **"Join Local Co-Op"** button for Player 2, mutes Player 2
   audio by default, applies the selected HUD scale preset, and shows a discreet Co-Op status badge.

## Technical Context

**Language/Version**:
- Handler Subsystem: TypeScript 5.x (compiled/bundled to ES5 JS for Nucleus Co-Op Jint runtime), Node.js 22.x toolchain.
- Companion Mod Subsystem: C# targeting `net35` (CS1 Unity 5.6 Mono runtime via `Microsoft.NETFramework.ReferenceAssemblies.net35`) with pure core multi-targeted to `net35;net8.0` for Linux/CI test execution.

**Primary Dependencies**:
- Handler: `esbuild` (ES5 bundling), `vitest` (TDD unit & contract tests), `ajv` (JSON Schema contract validation in tests), `typescript` (`tsc --noEmit`). Zero runtime dependencies in bundled `.js`.
- Companion Mod: `Microsoft.NETFramework.ReferenceAssemblies.net35`, `xUnit` (tests on `net8.0`), CS1 Managed DLLs (`ICities`, `Assembly-CSharp`, `ColossalManaged`, `UnityEngine`) + `CitiesHarmony.API` at mod-adapter boundary only; runtime reflection bridge to `CSM` (no hard `CSM.dll` binary lock). Zero external runtime NuGet DLLs shipped with the mod.

**Storage**: Per-instance local filesystem files only (`coop-session.json` manifest, per-instance structured logs, isolated Nucleus profile directories, and persistent Player 1 co-op saves in Nucleus's redirected `Saves/` folder).

**Testing**:
- Handler: `vitest` (unit + schema contract tests + ES5 bundle smoke test).
- Companion Mod Core: `dotnet test` (`xUnit` behavioral + contract fixture tests on `net8.0` on Linux/Windows).
- End-to-End Runtime Verification: Reproducible Windows manual smoke-test matrix in `quickstart.md` (Nucleus Co-Op + CS1 + CSM + ProtoInput + optional `citiescontrollermod`).

**Target Platform**:
- Authoring, builds & automated TDD: Linux (current workspace) and Windows.
- Live Execution Runtime: Windows 10/11 running *Cities: Skylines (2015)* (Steam or Epic Games) + Nucleus Co-Op + CSM + Harmony.

**Project Type**: Dual-subsystem desktop game co-op bridge (Nucleus Co-Op JS Handler + Unity/CS1 C# Companion Mod) linked by a versioned JSON/CLI contract.

**Performance Goals**:
- Launch-to-synchronized-city under 3 minutes (`SC-001`).
- Actionable diagnostic feedback on missing mod or port conflict within 5 seconds (`SC-005`).
- Zero busy-wait polling loops in Companion Mod; event-driven lifecycle (`LoadingExtensionBase` + user click).
- Stable 30+ minute continuous 2-instance session on typical single-PC hardware (`SC-003`).

**Constraints**:
- Strictly capped at **2 concurrent instances** (`MaxPlayers = 2`, 1 Host + 1 Client).
- Zero dependency on Steam Input.
- Single self-contained `.js` output for Nucleus Co-Op (ES5 compatible).
- `.NET Framework 3.5` runtime compatibility for CS1 mod assembly; zero external runtime NuGet DLLs to avoid mod conflicts.
- `.NET 8 SDK` needs to be installed in the Linux workspace before running C# `dotnet test` (currently only Node 22 / npm / pnpm / python3 are installed).

**Scale/Scope**: 2 local players on 1 PC (1-monitor split-screen or 2-monitor), 1 versioned JSON manifest contract (`v1.0.0`), 1 Nucleus handler bundle, 1 CS1 Companion Mod DLL + `CoopBridge.Core.dll`.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Pre-Design Status | Post-Design Status | Verification Notes |
| :--- | :--- | :--- | :--- |
| **I. Humble Object & Pure Core Architecture** | PASS | PASS | All handler logic sits in `handler/src/core/` (no Nucleus globals); all mod logic sits in `CoopBridge.Core` (no Unity/ICities/CSM types). `handler/src/nucleus/` and `CoopBridge.Mod` are thin adapters only. |
| **II. UB-Mode & Test-First Discipline** | PASS | PASS | TDD enforced via Vitest (`handler/`) and xUnit (`mod/tests/`). External inputs (Nucleus options, manifest JSON, CLI args) parsed once at boundary into strict domain types. Shared contract schema prevents duplication. |
| **III. Explicit JS-to-C# Bridge Contract** | PASS | PASS | Formalized in `contracts/session-manifest.schema.json` (`schemaVersion: "1.0.0"`) + shared golden fixtures tested by both Vitest and xUnit. Fail-loud diagnostics on version/field mismatch. |
| **IV. Decoupled Multiplayer Adapter (CSM-First)** | PASS | PASS | All CSM interaction isolated behind `IMultiplayerBridge` (`contracts/multiplayer-bridge.contract.md`), implemented by `CsmReflectionBridge` in `CoopBridge.Mod` with graceful missing-mod detection and fork swappability. |
| **V. Idempotent, Isolated Multi-Instance Lifecycle** | PASS | PASS | `UseNucleusEnvironment = true` isolates `%LOCALAPPDATA%` per player; Player 1 saves stay persistent and separate from single-player saves; per-instance manifest overwrite is atomic and idempotent on relaunch/crash recovery. |
| **VI. Two-Instance Cap, Lean Runtime & Structured Observability** | PASS | PASS | Hard cap `MaxPlayers = 2` enforced in types (`PlayerSlot = 0 \| 1`) and Nucleus metadata; `--noWorkshop` default; Player 2 muted by default; structured per-instance logs in both handler and mod; zero `N > 2` abstractions. |

**Gate Result:** PASS — Zero constitution violations. No complexity exemptions required.

## Project Structure

### Documentation (this feature)

```text
specs/001-two-player-local-coop/
├── plan.md                              # This file (/speckit-plan output)
├── research.md                          # Phase 0 research decisions
├── data-model.md                        # Phase 1 domain entities, invariants & state machine
├── quickstart.md                        # Phase 1 dev setup, TDD & Windows smoke-test guide
├── checklists/
│   └── requirements.md                  # Spec quality checklist (16/16 passing)
├── contracts/
│   ├── session-manifest.schema.json     # Versioned JS <-> C# manifest contract (v1.0.0)
│   ├── multiplayer-bridge.contract.md   # IMultiplayerBridge interface & CSM adapter contract
│   └── nucleus-handler.contract.md      # Nucleus Co-Op handler options, CLI & ProtoInput contract
└── tasks.md                             # Phase 2 output (/speckit-tasks - not created here)
```

### Source Code (repository root)

```text
contracts/
└── fixtures/                            # Shared golden JSON manifest fixtures (valid & invalid)
    ├── valid-host-splitscreen.json
    ├── valid-client-splitscreen.json
    └── invalid-version.json

handler/
├── package.json
├── tsconfig.json
├── vitest.config.ts
├── esbuild.config.mjs                   # Bundles src/nucleus/entry.ts -> dist/CitiesSkylines_LocalCoop.js (ES5)
├── src/
│   ├── core/                            # Pure, zero-Nucleus-API domain & orchestration
│   │   ├── types.ts                     # PlayerSlot (0|1), Role, HudScalePreset, SessionManifest
│   │   ├── options-parser.ts            # Boundary parsing & validation of Nucleus Context.Options
│   │   ├── port-validator.ts            # Port range validation & fallback selection
│   │   ├── manifest-builder.ts          # Builds & serializes v1.0.0 SessionManifest
│   │   ├── launch-args-builder.ts       # Builds Cities.exe CLI flags (-popupwindow, --noWorkshop, etc.)
│   │   ├── protoinput-profile.ts        # Derives ProtoInput + optional XInput flags from options
│   │   └── logger.ts                    # Structured log line formatter
│   └── nucleus/                         # Thin Humble Object adapter for Nucleus Co-Op runtime
│       ├── nucleus-globals.d.ts         # Type declarations for Nucleus Game / Context / Nucleus APIs
│       └── entry.ts                     # Wires Game.*, Game.AddOption, Game.Play -> core
├── tests/
│   ├── unit/                            # Pure unit tests (options, args, manifest, protoinput, ports)
│   └── contract/                        # Validates generated manifests against session-manifest.schema.json & fixtures
└── dist/
    └── CitiesSkylines_LocalCoop.js      # Generated self-contained ES5 Nucleus handler artifact

mod/
├── CSLocalCoop.sln
├── src/
│   ├── CoopBridge.Core/                 # Pure net35;net8.0 domain library (100% unit-testable)
│   │   ├── CoopBridge.Core.csproj
│   │   ├── Domain/
│   │   │   ├── PlayerRole.cs
│   │   │   ├── HudScalePreset.cs
│   │   │   ├── SessionConnectionState.cs
│   │   │   └── SessionManifest.cs
│   │   ├── Parsing/
│   │   │   ├── ManifestParser.cs        # Zero-dependency strict JSON boundary parser
│   │   │   └── CliArgParser.cs          # Extracts -coop-manifest path safely
│   │   ├── Services/
│   │   │   ├── HudScaleCalculator.cs    # Pure Auto/Compact/Normal scale computation
│   │   │   └── CoopSessionCoordinator.cs # Deterministic Host/Client state machine
│   │   └── Ports/                       # Hexagonal / Humble Object boundary interfaces
│   │       ├── IMultiplayerBridge.cs
│   │       ├── IAudioControl.cs
│   │       ├── IHudControl.cs
│   │       └── IStructuredLogger.cs
│   └── CoopBridge.Mod/                  # Thin net35 Unity/CS1/Harmony Humble Object assembly
│       ├── CoopBridge.Mod.csproj
│       ├── CoopBridgeMod.cs             # IUserMod entry point
│       ├── CoopLoadingExtension.cs      # LoadingExtensionBase (OnLevelLoaded -> Host auto-start)
│       ├── Adapters/
│       │   ├── CsmReflectionBridge.cs   # Decoupled reflection adapter to CSM MultiplayerManager
│       │   ├── UnityAudioAdapter.cs     # Applies MuteInstance on Player 2
│       │   ├── MainMenuJoinButton.cs    # One-click "Join Local Co-Op" UIButton for Player 2
│       │   ├── CoopStatusBadge.cs       # Discreet UIPanel displaying role + connection state
│       │   ├── UnityHudScaleAdapter.cs  # Applies computed UI scale to UIView
│       │   └── FileStructuredLogger.cs  # Per-instance structured log writer
│       └── Stubs/                       # Minimal compile-time reference stubs for Linux CI builds
└── tests/
    └── CoopBridge.Core.Tests/           # xUnit behavioral & contract fixture tests (net8.0)
        ├── CoopBridge.Core.Tests.csproj
        ├── Parsing/
        ├── Services/
        └── Contract/

scripts/
└── package-release.sh                   # Assembles distributable Windows package (handler .js + mod DLLs + README)
```

**Structure Decision**: A two-subsystem monorepo layout (`handler/` for TypeScript → ES5 Nucleus
Co-Op handler and `mod/` for C# `CoopBridge.Core` + `CoopBridge.Mod`) sharing golden contract
fixtures under `contracts/fixtures/`. This directly enforces Constitution Principles I, II, III,
and IV by keeping each stack's pure testable core cleanly isolated from its Windows/Unity runtime
adapter while sharing one verified schema.

## Complexity Tracking

No Constitution violations were identified; this section is intentionally empty.
