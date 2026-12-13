# Phase 0 Technical Research: Two-Player Local Co-Op for Cities: Skylines

**Feature**: `001-two-player-local-coop`  
**Date**: 2026-12-13  
**Spec**: [spec.md](./spec.md)

This document resolves all technical unknowns for building the **Nucleus Co-Op JS Handler** and
**C# Companion Mod** targeting *Cities: Skylines (2015)* + *CSM*.

---

## R1. Nucleus Co-Op Handler Runtime & Build Pipeline

- **Decision:** Author the Nucleus Co-Op handler in strict **TypeScript** (`handler/src/`) with
  **Vitest** for unit/contract TDD and bundle it via **esbuild** targeting **ES5** (self-contained
  IIFE, zero external runtime imports) into `dist/CitiesSkylines_LocalCoop.js`.
- **Rationale:** Nucleus Co-Op executes `.js` handlers inside an embedded .NET JavaScript engine
  (Jint), which historically supports ES5 reliably and expects a single flat `.js` file with global
  assignments (`Game.*`, `Context.*`). Authoring in TypeScript gives compile-time type safety,
  boundary discipline (Constitution Principle II), and fast Linux unit tests while emitting a
  zero-dependency ES5 bundle compatible with Nucleus Co-Op.
- **Alternatives Considered:**
  - *Raw hand-written `.js` file*: Rejected because mixing business logic (manifest building, port
    validation, layout math, CLI args) with Nucleus global side effects violates Principle I
    (Humble Object) and makes TDD painful.
  - *Webpack / Rollup*: Rejected as heavier than needed; `esbuild` bundles cleanly in milliseconds
    with minimal configuration.

---

## R2. Paradox Launcher Bypass, Profile Isolation & Mod Parity

- **Decision:** Point Nucleus Co-Op directly at `Cities.exe` (`Game.ExecutableName = "Cities.exe"`,
  `Game.SteamID = "255710"`) to bypass the Paradox Launcher completely. Enable
  `Game.UseNucleusEnvironment = true` so Nucleus redirects `%LOCALAPPDATA%` per player into
  isolated folders (`NucleusCoop\Player1\...` and `NucleusCoop\Player2\...`), keeping Player 1's
  persistent co-op saves (`AppData\Local\Colossal Order\Cities_Skylines\Saves`) completely separate
  from single-player saves (`FR-005`). Mirror/symlink the curated local mods directory
  (`Addons\Mods`) into both isolated profiles and pass `--noWorkshop` by default (`FR-004`), with a
  `Game.AddOption` toggle to omit `--noWorkshop` when the user opts into Steam Workshop.
- **Rationale:** Launching `Cities.exe` directly avoids Paradox Launcher's single-instance lock and
  focus stealing. `UseNucleusEnvironment = true` provides automatic, idempotent isolation of saves,
  logs, and `gameSettings.cgs` per player while preserving Player 1's co-op saves across restarts.
  Defaulting to `--noWorkshop` prevents Workshop bloat from exhausting RAM across 2 Unity instances
  and works across both Steam (with Goldberg emulation when needed) and Epic Games releases.
- **Alternatives Considered:**
  - *Sharing real `%LOCALAPPDATA%` with Player 1*: Rejected per Clarification Q1 to prevent
    accidental corruption of single-player cities.
  - *Requiring users to unsubscribe from Steam Workshop*: Rejected because `--noWorkshop` achieves
    clean isolation per launch without touching the user's Steam subscriptions.

---

## R3. Input Isolation (Dual KB+M and Optional XInput Without Steam Input)

- **Decision:** Configure **ProtoInput** in the Nucleus handler for Unity multi-KBM play:
  `Game.SupportsMultipleKeyboardsAndMice = true`, `Game.ProtoInput.FocusHooks = true`,
  `Game.ProtoInput.GetCursorPosHook = true`, `Game.ProtoInput.SetCursorPosHook = true`,
  `Game.ProtoInput.DrawFakeCursor = true`, `Game.ProtoInput.RawInputFilter = true`, and
  `Game.ProtoInput.MouseActivateFilter = true`. Add a pre-launch `Game.AddOption` toggle for
  **Controller Support (XInput Mod)** that enables `Game.ProtoInput.XinputHook = true` (and
  `Game.Hook.XInputEnabled = true`) when selected, isolating each physical XInput controller to its
  assigned instance without touching Steam Input (`FR-009`).
- **Rationale:** Unity 5.6 games pause or drop input on focus loss and fight over the single
  Windows cursor. ProtoInput's focus and cursor hooks solve dual KB+M cleanly, while its XInput
  hook routes Controller 1 → Instance 1 and Controller 2 → Instance 2 cleanly for community XInput
  mods like `cherry-412/citiescontrollermod` without Steam Input's multi-instance conflicts.
- **Alternatives Considered:**
  - *Steam Input*: Explicitly rejected by user requirement due to frequent breakage in split-screen.
  - *Custom Win32 RawInput inside our C# mod*: Rejected as duplicating Nucleus/ProtoInput's battle-
    tested injection layer (violates YAGNI and Principle I).

---

## R4. JS-to-C# Bridge Contract Delivery

- **Decision:** Use a versioned JSON **Co-Op Session Manifest** (`coop-session.json`, schema
  `1.0.0`) written per instance by the Nucleus handler via `Context.WriteTextFile(...)` into each
  instance's isolated `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\coop-session.json` and
  explicitly referenced via a CLI flag `-coop-manifest "<path>"` in `Context.StartArguments`.
- **Rationale:** Writing a structured JSON file per instance avoids Windows command-line quoting
  bugs, leaves a human-readable artifact for debugging on Windows (`FR-010`), and enforces a single
  atomic writer per instance (Constitution Principle V). Passing `-coop-manifest` makes discovery
  explicit while allowing a clean fallback to the isolated instance's default path.
- **Alternatives Considered:**
  - *Environment variables only*: Harder to inspect post-crash and more fragile across wrapper
    processes.
  - *CLI flags only*: Error-prone with spaces in player names/paths and harder to version cleanly.

---

## R5. C# Companion Mod Toolchain & Cross-Platform TDD

- **Decision:** Split the C# codebase into two SDK-style `.csproj` projects:
  1. `CoopBridge.Core` — Pure domain, manifest parser/validator, session coordinator state machine,
     HUD scale calculator, and `IMultiplayerBridge` interface. Multi-targeted to `net35;net8.0`
     using `Microsoft.NETFramework.ReferenceAssemblies.net35` (so it compiles to `.NET 3.5` for CS1
     on Linux/Windows AND executes fast xUnit TDD suites on `net8.0` on Linux!). Uses a tiny,
     self-contained zero-dependency JSON parser for `SessionManifest` to avoid DLL conflicts inside
     CS1's `Addons/Mods` folder.
  2. `CoopBridge.Mod` — Thin CS1/Unity/Harmony Humble Object assembly targeting `net35` (`ICities`,
     `ColossalManaged`, `UnityEngine`, `Assembly-CSharp`, `CitiesHarmony.API`). Builds against real
     CS1 Managed DLLs on Windows (via `$(CS1_MANAGED_DIR)` property) and against minimal compile-
     time reference stubs in CI/Linux when game binaries are absent.
- **Rationale:** *Cities: Skylines 1* runs Unity 5.6 / Mono `.NET Framework 3.5`. SDK-style
  projects with `Microsoft.NETFramework.ReferenceAssemblies.net35` compile `net35` cleanly on
  modern `.NET 8 SDK` (Linux or Windows) without requiring legacy Visual Studio targeting packs or
  Mono. Keeping zero external runtime NuGet DLLs prevents version clashes with other CS1 mods.
- **Note on Current Workspace:** `.NET SDK` (`dotnet`) is not yet installed in this Linux container
  (only `node v22`, `npm`, `pnpm`, `python3` are present). Installing `.NET 8 SDK` on Linux (or
  installing locally under `~/.dotnet`) is a one-time setup step documented in `quickstart.md` and
  tracked as an early setup task in `tasks.md`.
- **Alternatives Considered:**
  - *Mono `mcs` build*: Legacy toolchain with poorer test runner ergonomics than modern `dotnet
    test` + xUnit.
  - *Single monolithic `.csproj` referencing Unity DLLs directly*: Violates Principle I (Humble
    Object) and prevents running unit tests on Linux without Unity runtime stubs everywhere.

---

## R6. Decoupled CSM Integration (`IMultiplayerBridge`)

- **Decision:** Implement `CsmReflectionBridge : IMultiplayerBridge` inside `CoopBridge.Mod` using
  targeted runtime reflection against the loaded `CSM` assembly (`MultiplayerManager.Instance`,
  `ServerConfig`, `ClientConfig`, `StartGameServer`, `ConnectToServer`) rather than a hard binary
  reference to `CSM.dll`.
- **Rationale:**
  1. Satisfies Constitution Principle IV (swappable if CSM updates or user runs a fork like Tango).
  2. Eliminates missing-assembly crashes if CSM is absent or disabled: `IsAvailable()` returns
     `false` cleanly and surfaces the clear user-facing diagnostic required by `FR-010` & `SC-005`.
  3. Allows compiling `CoopBridge.Mod` cleanly without redistributing third-party `CSM.dll`.
- **Default Port:** CSM's standard UDP port is `4230`. The handler defaults to `4230` with a
  pre-launch option to choose an alternative port (e.g., `4230`–`4239`) if occupied (`Edge Case:
  Port already occupied`).
- **Alternatives Considered:**
  - *Compile-time reference to `CSM.dll`*: Couples releases tightly to one exact CSM build and
    throws `FileNotFoundException` at mod load if CSM isn't enabled.
  - *Simulating mouse clicks on CSM's UI panels*: Fragile across UI scaling and translations.

---

## R7. Audio Muting, HUD Scaling & Main Menu Integration in CS1

- **Decision:**
  - **Audio Muting (`FR-013`):** In `CoopBridge.Mod`, when `manifest.Audio.MuteInstance == true`
    (default `true` for Player 2, `false` for Player 1), mute output cleanly via CS1's
    `AudioManager` / `SavedFloat(Settings.mainAudioVolume)` (restorable in-game if the user wants
    audio on separate headsets), avoiding global OS mixer hacks.
  - **HUD Scaling (`FR-012`):** Compute the target scale factor in pure `HudScaleCalculator`
    (`Normal` → `1.00`, `Compact` → `0.80`, `Auto` → derived from `min(windowWidth / 1920,
    windowHeight / 1080)` clamped to `[0.75, 1.00]` when in single-monitor split-screen, or `1.00`
    on full-screen dual monitors). Apply it in the thin Unity adapter via `UIView` / UI scale root
    and attach a lightweight corner `UIPanel` Co-Op status badge showing `P1 Host` / `P2 Client` +
    live `SessionConnectionState`.
  - **Player 2 One-Click Join (`FR-008`):** Inject a single clearly labeled `UIButton`
    (`"Join Local Co-Op"`) into CS1's `MainMenu` panel when `manifest.Player.Role == Client`. Clicking
    triggers `CoopSessionCoordinator.RequestJoin()`, invoking `IMultiplayerBridge.JoinHost(...)` and
    displaying non-blocking feedback if Player 1 is not hosting yet.
- **Rationale:** Keeps every calculation and state transition in `CoopBridge.Core` (100% TDD) while
  keeping Unity/ColossalFramework calls minimal, predictable, and easy to smoke-test on Windows.
- **Alternatives Considered:**
  - *Patching every individual CS1 HUD panel layout*: High fragility and maintenance burden across
    resolutions and DLCs; global scale + discreet status badge delivers reliable split-screen
    usability per Clarification Q4.
