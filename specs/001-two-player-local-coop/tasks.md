---

description: "Actionable, dependency-ordered TDD task list for Two-Player Local Co-Op for Cities: Skylines"
---

# Tasks: Two-Player Local Co-Op for Cities: Skylines

**Input**: Design documents from `/specs/001-two-player-local-coop/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`

**Tests**: MANDATORY per Constitution Principle II (**UB-Mode & Test-First Discipline**). Every user
story writes failing behavioral/contract tests FIRST before production code, keeping runtime
adapters thin (Humble Object).

**Organization**: Tasks are grouped by user story (`US1`–`US4`) in priority order so each story is
an independently testable increment.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (`[US1]`, `[US2]`, `[US3]`, `[US4]`) — required in user story phases only
- Every task includes exact repository-relative file paths

## Path Conventions

- **Shared Contract Fixtures**: `contracts/fixtures/`
- **Nucleus Handler Subsystem (TypeScript → ES5)**: `handler/src/core/`, `handler/src/nucleus/`, `handler/tests/`
- **Companion Mod Subsystem (C# `net35;net8.0`)**: `mod/src/CoopBridge.Core/`, `mod/src/CoopBridge.Mod/`, `mod/tests/CoopBridge.Core.Tests/`
- **Packaging**: `scripts/package-release.sh`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Initialize dual-stack project structure, toolchains, and shared contract fixtures.

- [X] T001 Create repository directory scaffolding (`contracts/fixtures/`, `handler/src/core/`, `handler/src/nucleus/`, `handler/tests/unit/`, `handler/tests/contract/`, `mod/src/CoopBridge.Core/`, `mod/src/CoopBridge.Mod/`, `mod/tests/CoopBridge.Core.Tests/`, `scripts/`) per `specs/001-two-player-local-coop/plan.md`
- [X] T002 [P] Initialize TypeScript + Vitest + esbuild project with strict compiler settings and scripts (`typecheck`, `test`, `build`) in `handler/package.json`, `handler/tsconfig.json`, `handler/vitest.config.ts`, and `handler/esbuild.config.mjs`
- [X] T003 [P] Ensure `.NET 8 SDK` (`dotnet`) is available in the workspace and create C# solution and SDK-style project files (`net35;net8.0` for core with `Microsoft.NETFramework.ReferenceAssemblies.net35`, `net35` for mod, `net8.0` xUnit for tests) in `mod/CSLocalCoop.sln`, `mod/src/CoopBridge.Core/CoopBridge.Core.csproj`, `mod/src/CoopBridge.Mod/CoopBridge.Mod.csproj`, and `mod/tests/CoopBridge.Core.Tests/CoopBridge.Core.Tests.csproj`
- [X] T004 [P] Create shared golden JSON contract fixtures conforming to `specs/001-two-player-local-coop/contracts/session-manifest.schema.json` in `contracts/fixtures/valid-host-splitscreen.json`, `contracts/fixtures/valid-client-splitscreen.json`, and `contracts/fixtures/invalid-version.json`
- [X] T005 [P] Add `.gitignore` excluding build outputs (`handler/node_modules/`, `handler/dist/`, `mod/**/bin/`, `mod/**/obj/`, `release/`) in `.gitignore`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Establish shared contract domain types, boundary validators, structured logging formatters, and cross-stack contract tests that ALL user stories depend on.

**⚠️ CRITICAL**: No user story implementation begins until Phase 2 passes all unit and contract tests.

### Foundational Tests (Write FIRST — Must FAIL Before Implementation)

- [X] T006 [P] Write failing JSON Schema, golden fixture contract tests (validating `schemaVersion === "1.0.0"`, `sessionId` matching `^[a-zA-Z0-9_-]{4,64}$`, `slot` strictly `0 | 1` paired with `"host" | "client"`, `name` trimmed `1..32` chars, `hostAddress === "127.0.0.1"`, `port` in `[1024, 65535]`, `windowWidth >= 640`, `windowHeight >= 480`), and structured log formatter tests (`timestamp`, `component`, `instance`, `role`, `session`, `port`, `state`, `event`) in `handler/tests/contract/session-manifest.contract.test.ts` and `handler/tests/unit/logger.test.ts`
- [X] T007 [P] Write failing C# manifest parser and golden fixture contract tests (verifying valid fixtures parse into immutable `SessionManifest` and rejecting wrong `schemaVersion`, `slot > 1`, mismatched `slot`/`role`, invalid `hostAddress`, out-of-range `port`, or missing fields with explicit `BridgeErrorCode`) in `mod/tests/CoopBridge.Core.Tests/Contract/SessionManifestContractTests.cs`
- [X] T008 [P] Write failing C# CLI argument parser tests (extracting `-coop-manifest <path>` with spaces/quotes and falling back cleanly when absent) in `mod/tests/CoopBridge.Core.Tests/Parsing/CliArgParserTests.cs`

### Foundational Implementation

- [X] T009 [P] Define strict TypeScript domain types (`PlayerSlot = 0 | 1`, `PlayerRole`, `LayoutMode`, `HudScalePreset`, `CoOpSessionManifest`, `HandlerOptions`, `WindowBounds`) and structured log formatter in `handler/src/core/types.ts` and `handler/src/core/logger.ts`
- [X] T010 [P] Create C# domain value objects and enums (`PlayerRole`, `HudScalePreset`, `LayoutMode`, `SessionConnectionState`, `BridgeErrorCode`, `BridgeActionResult`, immutable `SessionManifest`) in `mod/src/CoopBridge.Core/Domain/PlayerRole.cs`, `mod/src/CoopBridge.Core/Domain/HudScalePreset.cs`, `mod/src/CoopBridge.Core/Domain/SessionConnectionState.cs`, and `mod/src/CoopBridge.Core/Domain/SessionManifest.cs`
- [X] T011 [P] Define C# Hexagonal/Humble Object port interfaces (`IMultiplayerBridge`, `IAudioControl`, `IHudControl`, `IStructuredLogger`) matching `specs/001-two-player-local-coop/contracts/multiplayer-bridge.contract.md` in `mod/src/CoopBridge.Core/Ports/IMultiplayerBridge.cs`, `mod/src/CoopBridge.Core/Ports/IAudioControl.cs`, `mod/src/CoopBridge.Core/Ports/IHudControl.cs`, and `mod/src/CoopBridge.Core/Ports/IStructuredLogger.cs`
- [X] T012 Implement zero-dependency strict JSON boundary parser and `SessionManifest` validator (`ManifestParser`) and `-coop-manifest` extractor (`CliArgParser`) in `mod/src/CoopBridge.Core/Parsing/ManifestParser.cs` and `mod/src/CoopBridge.Core/Parsing/CliArgParser.cs` (makes T007 and T008 pass)
- [X] T013 Implement Nucleus handler manifest validator/serializer helper in `handler/src/core/manifest-builder.ts` (makes T006 pass)
- [X] T014 [P] Add minimal compile-time reference stubs for CS1/Unity/Harmony types (`ICities`, `ColossalFramework.UI`, `UnityEngine`, `AudioManager`) guarded by a conditional MSBuild flag so `CoopBridge.Mod` compiles cleanly on Linux CI when `CS1_MANAGED_DIR` is not set in `mod/src/CoopBridge.Mod/Stubs/GameStubs.cs`

**Checkpoint**: Both `handler` (`npm test`) and `mod` (`dotnet test`) pass foundational domain & schema contract tests cleanly.

---

## Phase 3: User Story 1 - Launch and Play Two Isolated Instances Side-by-Side (Priority: P1) 🎯 MVP

**Goal**: Deliver a self-contained ES5 Nucleus Co-Op `.js` handler that launches strictly 2 isolated instances of `Cities.exe` (bypassing Paradox Launcher), supports 1-monitor split-screen and 2-monitor layouts, configures dual KB+M ProtoInput isolation, isolates Player 1's persistent co-op saves and curated local mods (`--noWorkshop` default), and writes each instance's `coop-session.json` manifest.

**Independent Test**: Run `npm run typecheck && npm test && npm run build` in `handler/` (proving all options, port validation, CLI args, dual KB+M ProtoInput config, manifest generation, and ES5 bundle syntax pass), and execute Windows Smoke Test `W1` from `specs/001-two-player-local-coop/quickstart.md`.

### Tests for User Story 1 (Write FIRST — Must FAIL Before Implementation) ⚠️

- [X] T015 [P] [US1] Write failing unit tests for `OptionsParser` and `PortValidator` (default port `4230`, allowed range `1024..65535`, `SteamWorkshop` default `"Disabled"`, `HudScalePreset` default `"Auto"`, `MutePlayer2Audio` default `"Enabled"`, rejecting invalid slot `>= 2` and invalid ports) in `handler/tests/unit/options-and-port.test.ts`
- [X] T016 [P] [US1] Write failing unit tests for `LaunchArgsBuilder` (always emitting `-popupwindow`, `-screen-width`, `-screen-height`, quoted `-coop-manifest`, adding `--noWorkshop` when `steamWorkshopEnabled === false`, omitting `--noWorkshop` when `true`) in `handler/tests/unit/launch-args-builder.test.ts`
- [X] T017 [P] [US1] Write failing unit tests for `ManifestBuilder` layout inference (`split_horizontal`, `split_vertical`, `dual_monitor`), `slot 0 -> host` / `slot 1 -> client`, shared launch-scoped `sessionId` (created once for `slot 0` and reused identically for `slot 1`), distinct player names, `muteInstance` default (`false` P1, `true` P2), curated local `Addons\Mods` source/target path resolution, and schema conformance in `handler/tests/unit/manifest-builder.test.ts`
- [X] T018 [P] [US1] Write failing unit tests for default dual KB+M `ProtoInputProfile` (`FocusHooks`, `GetCursorPosHook`, `SetCursorPosHook`, `DrawFakeCursor`, `RawInputFilter`, `MouseActivateFilter` enabled; `XinputHook` disabled by default) and ES5 bundle verification (no ES6 `const`/`let`/arrow functions/imports in `handler/dist/CitiesSkylines_LocalCoop.js`) in `handler/tests/unit/protoinput-and-bundle.test.ts`

### Implementation for User Story 1

- [X] T019 [P] [US1] Implement `OptionsParser` and `PortValidator` in `handler/src/core/options-parser.ts` and `handler/src/core/port-validator.ts` (makes T015 pass)
- [X] T020 [P] [US1] Implement `LaunchArgsBuilder` in `handler/src/core/launch-args-builder.ts` (makes T016 pass)
- [X] T021 [US1] Extend `ManifestBuilder` with layout-mode inference (`split_horizontal`, `split_vertical`, `dual_monitor`), launch-scoped `sessionId` coordinator (`slot 0` creates, `slot 1` reuses), distinct player naming, curated `Addons\Mods` mirror path helper, and per-instance manifest construction in `handler/src/core/manifest-builder.ts` (makes T017 pass)
- [X] T022 [P] [US1] Implement `ProtoInputProfile` derivation for dual KB+M in `handler/src/core/protoinput-profile.ts` (makes unit assertions in T018 pass)
- [X] T023 [US1] Create Nucleus global type declarations in `handler/src/nucleus/nucleus-globals.d.ts` and thin Humble Object handler entry point (`Game.ExecutableName = "Cities.exe"`, `Game.SteamID = "255710"`, `Game.MaxPlayers = 2`, `Game.MaxPlayersOneMonitor = 2`, `Game.UseNucleusEnvironment = true`, `Game.AddOption` definitions, shared curated `Addons\Mods` mirroring/symlinking into both isolated player profiles, `Game.Play` delegating to pure core with shared `sessionId` across P1/P2 and writing `coop-session.json`) in `handler/src/nucleus/entry.ts`
- [X] T024 [US1] Configure `handler/esbuild.config.mjs` to emit self-contained ES5 `handler/dist/CitiesSkylines_LocalCoop.js` and verify `npm run typecheck && npm test && npm run build` pass (makes bundle check in T018 pass)

**Checkpoint**: User Story 1 is independently complete — a tested, self-contained ES5 Nucleus Co-Op handler is ready for 2-instance launch validation.

---

## Phase 4: User Story 2 - Seamless Local Host-and-Join Session Flow (Priority: P1)

**Goal**: Deliver the C# Companion Mod (`CoopBridge.Core` + `CoopBridge.Mod`) that validates `coop-session.json`, auto-hosts CSM on `127.0.0.1:<port>` when Player 1 loads a city, exposes a preconfigured one-click **"Join Local Co-Op"** button in Player 2's main menu (handling early join gracefully and allowing reconnect), mutes Player 2 audio by default (`FR-013`), and writes per-instance structured logs (`FR-010`).

**Independent Test**: Run `dotnet test mod/CSLocalCoop.sln` and `dotnet build mod/src/CoopBridge.Mod/CoopBridge.Mod.csproj -c Release` (proving every Host/Client state transition, missing-CSM diagnostic, port-in-use error, early-join notice, and audio mute policy passes), and execute Windows Smoke Tests `W2`, `W3`, and `W5` from `specs/001-two-player-local-coop/quickstart.md`.

### Tests for User Story 2 (Write FIRST — Must FAIL Before Implementation) ⚠️

- [X] T025 [P] [US2] Write failing behavioral tests for `CoopSessionCoordinator` Host lifecycle (`Initializing -> WaitingForCityLoad -> Hosting` on `OnCityLoaded`, idempotent repeat `OnCityLoaded`, `OnCityUnloaded -> Disconnected -> WaitingForCityLoad`, `PortInUse` error, `MultiplayerModMissing` error within startup check) in `mod/tests/CoopBridge.Core.Tests/Services/HostCoordinatorTests.cs`
- [X] T026 [P] [US2] Write failing behavioral tests for `CoopSessionCoordinator` Client lifecycle (`Initializing -> ReadyToJoin`, `RequestJoin -> Connecting -> Connected`, non-blocking `HostNotReady` returning cleanly to `ReadyToJoin` with actionable message, disconnect + one-click rejoin, `MultiplayerModMissing` diagnostic, and default audio mute applied when `manifest.Audio.MuteInstance == true`) in `mod/tests/CoopBridge.Core.Tests/Services/ClientCoordinatorTests.cs`

### Implementation for User Story 2

- [X] T027 [US2] Implement `CoopSessionCoordinator` pure state machine and lifecycle orchestration (using `IMultiplayerBridge`, `IAudioControl`, `IHudControl`, and `IStructuredLogger`) in `mod/src/CoopBridge.Core/Services/CoopSessionCoordinator.cs` (makes T025 and T026 pass)
- [X] T028 [P] [US2] Implement decoupled `CsmReflectionBridge : IMultiplayerBridge` (runtime assembly discovery of `CSM.Networking.MultiplayerManager`, `ServerConfig`, `ClientConfig`, `StartGameServer`, `ConnectToServer`, `StopEverything`, translating exceptions into `BridgeActionResult` with `MultiplayerModMissing`/`PortInUse`/`HostNotReady`/`ConnectionFailed`) in `mod/src/CoopBridge.Mod/Adapters/CsmReflectionBridge.cs`
- [X] T029 [P] [US2] Implement `FileStructuredLogger : IStructuredLogger` (per-instance key-value log lines with timestamp, instance, role, session, port, state, event, errorCode) and `UnityAudioAdapter : IAudioControl` (muting Player 2 audio cleanly via CS1 audio settings while preserving manual override) in `mod/src/CoopBridge.Mod/Adapters/FileStructuredLogger.cs` and `mod/src/CoopBridge.Mod/Adapters/UnityAudioAdapter.cs`
- [X] T030 [P] [US2] Implement thin `MainMenuJoinButton` UI adapter injecting the one-click `"Join Local Co-Op"` button into Player 2's main menu and displaying non-blocking status feedback on `HostNotReady` or `Error` in `mod/src/CoopBridge.Mod/Adapters/MainMenuJoinButton.cs`
- [X] T031 [US2] Wire `CoopBridgeMod : IUserMod` and `CoopLoadingExtension : LoadingExtensionBase` (reading `-coop-manifest` or default isolated path, initializing `CoopSessionCoordinator`, triggering `OnCityLoaded`/`OnCityUnloaded`, and tearing down cleanly on exit) in `mod/src/CoopBridge.Mod/CoopBridgeMod.cs` and `mod/src/CoopBridge.Mod/CoopLoadingExtension.cs`

**Checkpoint**: Both P1 user stories (US1 + US2) are complete — full 2-player launch + automated Host + one-click Client join + Player 2 mute + diagnostics work end-to-end.

---

## Phase 5: User Story 3 - Input Flexibility Including Gamepad Option Without Steam Input (Priority: P2)

**Goal**: Enable optional per-instance XInput gamepad routing in the Nucleus Co-Op handler (without Steam Input) so players with a community controller mod (e.g., `citiescontrollermod`) can play with 1–2 gamepads or hybrid KB+M + gamepad setups.

**Independent Test**: Run `npm test && npm run build` in `handler/` proving `ControllerSupport = "Enabled"` activates XInput isolation hooks while preserving dual KB+M defaults when `"Disabled"`, and execute Windows Smoke Test `W4` from `specs/001-two-player-local-coop/quickstart.md`.

### Tests for User Story 3 (Write FIRST — Must FAIL Before Implementation) ⚠️

- [ ] T032 [P] [US3] Write failing unit tests verifying `ControllerSupport = "Enabled"` sets `controllerXInputEnabled: true` in `CoOpSessionManifest` and enables `XinputHook` / `Hook.XInputEnabled` while keeping `DrawFakeCursor` active for hybrid KB+M + gamepad play in `handler/tests/unit/controller-xinput.test.ts`

### Implementation for User Story 3

- [ ] T033 [US3] Update `handler/src/core/options-parser.ts` and `handler/src/core/protoinput-profile.ts` to derive XInput routing hooks from `ControllerSupport` option (makes T032 pass)
- [ ] T034 [US3] Wire conditional `Game.ProtoInput.XinputHook` and `Game.Hook.XInputEnabled` in `handler/src/nucleus/entry.ts` and rebuild `handler/dist/CitiesSkylines_LocalCoop.js`

**Checkpoint**: User Story 3 is complete — dual KB+M works out of the box and optional XInput controller routing works without Steam Input.

---

## Phase 6: User Story 4 - Split-Screen Ergonomics and Resource-Conscious Play (Priority: P3)

**Goal**: Apply the selected pre-launch HUD scale preset (`Auto`, `Compact`, `Normal`), render a discreet Co-Op status badge (role + live connection state), and guarantee idempotent recovery from crashes or stale session manifests.

**Independent Test**: Run `dotnet test mod/CSLocalCoop.sln` and `npm test` in `handler/` proving `HudScaleCalculator` math, badge state updates, and idempotent relaunch behavior pass, and execute Windows Smoke Tests `W1`, `W5`, and `W6` from `specs/001-two-player-local-coop/quickstart.md`.

### Tests for User Story 4 (Write FIRST — Must FAIL Before Implementation) ⚠️

- [ ] T035 [P] [US4] Write failing unit tests for `HudScaleCalculator` (`Normal -> 1.00f`, `Compact -> 0.80f`, `Auto` on `dual_monitor -> 1.00f`, `Auto` on split-screen `clamp(min(w/1920f, h/1080f), 0.75f, 1.00f)` rounded to 2 decimal places across `960x1080`, `1920x540`, `1280x1440`, `1920x1080`) in `mod/tests/CoopBridge.Core.Tests/Services/HudScaleCalculatorTests.cs`
- [ ] T036 [P] [US4] Write failing unit tests for idempotent session manifest overwrite, stale-session replacement, and fresh launch-scoped `sessionId` regeneration on a new `slot 0` launch (ensuring P1+P2 share one `sessionId` per launch while repeated launches produce clean new IDs without leftover artifacts) in `handler/tests/unit/idempotent-launch.test.ts`

### Implementation for User Story 4

- [ ] T037 [US4] Implement `HudScaleCalculator` in `mod/src/CoopBridge.Core/Services/HudScaleCalculator.cs` and invoke it during `CoopSessionCoordinator` initialization (makes T035 pass)
- [ ] T038 [P] [US4] Implement `UnityHudScaleAdapter : IHudControl` (applying computed UI scale to `UIView`) and `CoopStatusBadge` (discreet corner `UIPanel` displaying `P1 Host` / `P2 Client` + live `SessionConnectionState` and diagnostic text) in `mod/src/CoopBridge.Mod/Adapters/UnityHudScaleAdapter.cs` and `mod/src/CoopBridge.Mod/Adapters/CoopStatusBadge.cs`
- [ ] T039 [US4] Enforce idempotent manifest overwrite and stale-file cleanup in `handler/src/core/manifest-builder.ts` and `handler/src/nucleus/entry.ts` (makes T036 pass)

**Checkpoint**: All 4 user stories (US1–US4) are independently implemented and verified by automated tests.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Packaging, user documentation for community sharing, UB-mode quality audit, and end-to-end verification pass.

- [ ] T040 [P] Create distributable Windows release packager bundling `handler/dist/CitiesSkylines_LocalCoop.js`, `CoopBridge.Core.dll`, `CoopBridge.Mod.dll`, and setup docs in `scripts/package-release.sh`
- [ ] T041 [P] Write clear community-facing installation, curated mods setup (Harmony + CSM + CoopBridge + optional `citiescontrollermod`), and troubleshooting guide in `README.md`
- [ ] T042 Run UB-mode "Then Make it Right" audit across `handler/src/` and `mod/src/`: check function complexity (CRAP < 10), eliminate structural duplication, remove dead code, and ensure all tests stay green
- [ ] T043 Execute full automated validation suite from `specs/001-two-player-local-coop/quickstart.md` (`handler` typecheck + tests + ES5 build, `mod` `dotnet test` + `Release` build, and `./scripts/package-release.sh`)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: Starts immediately.
- **Phase 2 (Foundational)**: Depends on Phase 1 — BLOCKS all user stories (`US1`–`US4`).
- **Phase 3 (`US1`, P1 — Handler)**: Depends on Phase 2. Independently testable MVP slice!
- **Phase 4 (`US2`, P1 — Companion Mod + CSM Bridge)**: Depends on Phase 2 (can even run in parallel with Phase 3 once Phase 2's contract & fixtures exist!).
- **Phase 5 (`US3`, P2 — Optional XInput Gamepad)**: Depends on Phase 3 (`handler` core & `entry.ts`).
- **Phase 6 (`US4`, P3 — Split-Screen HUD & Idempotency)**: Depends on Phase 3 (`handler`) and Phase 4 (`CoopSessionCoordinator`).
- **Phase 7 (Polish & Packaging)**: Depends on Phases 3–6.

### Parallel Opportunities

- **Phase 1:** `T002`, `T003`, `T004`, `T005` run in parallel after `T001`.
- **Phase 2:** All foundational test tasks (`T006`, `T007`, `T008`) run in parallel; then pure domain definitions (`T009`, `T010`, `T011`, `T014`) run in parallel.
- **Cross-Story Parallelism:** After Phase 2, **US1 (`handler/`)** and **US2 (`mod/`)** touch completely separate directories and can be developed in parallel while staying synchronized via `contracts/fixtures/` and `session-manifest.schema.json`.
- **Within Each Story:** All `[P]` test files can be written in parallel first, followed by `[P]` core modules/adapters.

---

## Parallel Example: User Story 1 & User Story 2

```bash
# Write failing TDD tests in parallel (Phase 3 - US1):
Task: T015 [P] [US1] handler/tests/unit/options-and-port.test.ts
Task: T016 [P] [US1] handler/tests/unit/launch-args-builder.test.ts
Task: T017 [P] [US1] handler/tests/unit/manifest-builder.test.ts
Task: T018 [P] [US1] handler/tests/unit/protoinput-and-bundle.test.ts

# Write failing TDD tests in parallel (Phase 4 - US2):
Task: T025 [P] [US2] mod/tests/CoopBridge.Core.Tests/Services/HostCoordinatorTests.cs
Task: T026 [P] [US2] mod/tests/CoopBridge.Core.Tests/Services/ClientCoordinatorTests.cs
```

---

## Implementation Strategy

### MVP First (Phase 1 + Phase 2 + US1 + US2)

1. Complete **Phase 1 (Setup)** and **Phase 2 (Foundational)** to lock down the JS↔C# contract (`v1.0.0`) with green contract tests on both sides.
2. Deliver **US1 (Nucleus Handler)** → verify ES5 bundle and 2-instance isolated launch.
3. Deliver **US2 (Companion Mod + CSM Bridge)** → verify Host auto-start, Player 2 one-click join, audio mute, and diagnostics.
4. **STOP & VALIDATE** on Windows (`W1`–`W3`, `W5`) before layering P2/P3 refinements.

### Incremental Delivery

- Increment 1 (MVP Core): Setup + Foundational + **US1** + **US2** (full playable 2-player local co-op with dual KB+M).
- Increment 2: **US3** (optional XInput gamepad routing without Steam Input).
- Increment 3: **US4** (split-screen HUD scale presets, Co-Op status badge, idempotent recovery hardening).
- Increment 4: **Phase 7** (community release package, README, UB-mode quality audit).

---

## Notes

- Every task follows **UB-mode**: write failing test → watch it fail for the expected reason → write smallest passing code → refactor cleanly.
- Keep commits small and ordered (e.g., per checkpoint or logical unit) stating *why*, *what changed*, and *how it was verified*.
- Keep `handler/src/nucleus/entry.ts` and `mod/src/CoopBridge.Mod/` strictly as thin Humble Objects; never embed business rules or complex conditionals inside runtime adapters.
