# Quickstart & Validation Guide: Two-Player Local Co-Op

**Feature**: `001-two-player-local-coop`  
**Contracts**: [session-manifest.schema.json](./contracts/session-manifest.schema.json) |
[multiplayer-bridge.contract.md](./contracts/multiplayer-bridge.contract.md) |
[nucleus-handler.contract.md](./contracts/nucleus-handler.contract.md)  
**Data Model**: [data-model.md](./data-model.md)

This guide defines how to run automated TDD checks on Linux/Windows and how to validate the built
artifacts end-to-end on Windows with *Cities: Skylines (2015)*, Nucleus Co-Op, and CSM.

---

## 1. Development Prerequisites (Linux / Windows)

- **Handler Subsystem (TypeScript → ES5):**
  - Node.js `>= 22` and `npm` (already installed in workspace).
- **Companion Mod Subsystem (C# `net35` + `net8.0` tests):**
  - `.NET 8 SDK` (`dotnet`) — required to build `CoopBridge.Core` (`net35;net8.0`) and execute
    `dotnet test` on Linux or Windows.
  - On Windows (final mod packaging against real game binaries): set environment variable
    `CS1_MANAGED_DIR` to `<Cities_Skylines>\Cities_Data\Managed`.

---

## 2. Automated Verification Commands (Once Implemented)

### Handler Unit, Contract & Bundle Checks
```bash
cd handler
npm install
npm run typecheck      # tsc --noEmit (strict mode)
npm test               # Vitest unit tests + JSON Schema contract tests
npm run build          # Bundles dist/CitiesSkylines_LocalCoop.js (ES5)
```
**Expected Outcome:** All unit and contract tests pass, `dist/CitiesSkylines_LocalCoop.js` parses as
valid ES5 with zero external `require`/`import` statements, and all generated manifests conform to
`specs/001-two-player-local-coop/contracts/session-manifest.schema.json`.

### Companion Mod Core Unit & Contract Checks
```bash
cd mod
dotnet test CSLocalCoop.sln
dotnet build src/CoopBridge.Mod/CoopBridge.Mod.csproj -c Release
```
**Expected Outcome:** All xUnit tests in `CoopBridge.Core.Tests` pass (including shared golden
fixtures under `contracts/fixtures/`), and `CoopBridge.Mod.dll` + `CoopBridge.Core.dll` compile
cleanly targeting `net35`.

### Distributable Package Build
```bash
./scripts/package-release.sh
```
**Expected Outcome:** Produces a self-contained folder containing:
- `CitiesSkylines_LocalCoop.js` (Nucleus Co-Op handler)
- `CoopBridge/` (`CoopBridge.Core.dll`, `CoopBridge.Mod.dll`) for `Addons\Mods\`
- Setup & troubleshooting README.

---

## 3. Windows End-to-End Smoke-Test Matrix

### Prerequisites on Windows Test PC
1. *Cities: Skylines (2015)* (Steam or Epic Games) installed.
2. **Nucleus Co-Op** installed and `CitiesSkylines_LocalCoop.js` placed in Nucleus's `handlers/`
   directory.
3. Curated local mods placed in the shared `Addons\Mods\` folder:
   - `Harmony` (`CitiesHarmony`)
   - `CSM` (*Cities: Skylines Multiplayer*)
   - `CoopBridge` (our built Companion Mod)
   - *(Optional, for Scenario 4)* `citiescontrollermod` + `XInputInterface.dll` (Steam Input OFF).

### Validation Scenarios

| # | Scenario | Maps To | Expected Pass Criteria |
| :--- | :--- | :--- | :--- |
| **W1** | **1-Monitor Vertical Split-Screen Launch** — Assign 2 KB+M in Nucleus, select `Auto` HUD scale, launch. | US1, US4, `FR-001..003`, `FR-012`, `SC-002` | Both windows launch directly into CS1 (no Paradox Launcher), tile cleanly, show independent fake cursors, accept simultaneous input with zero focus loss, and HUD tools are legible. |
| **W2** | **2-Monitor Full-Screen Launch + Host & One-Click Join** — P1 starts/loads a city in its dedicated co-op save folder; P2 clicks `"Join Local Co-Op"`. | US1, US2, `FR-005..008`, `FR-013`, `SC-001` | P1 auto-hosts on `127.0.0.1:4230`; P2 joins in 1 click without typing IP/port; P2 audio is muted by default; roads/zones sync immediately; total time from launch to playing `< 3 min`. |
| **W3** | **Early Join & Reconnect Handling** — P2 clicks `"Join Local Co-Op"` before P1 loads a city; later P2 disconnects and reconnects. | Edge Cases, `FR-008`, `SC-005` | Non-blocking `"Player 1 has not started hosting yet..."` message appears within 5s; after P1 hosts, P2 connects cleanly; P1's single-player saves remain completely untouched. |
| **W4** | **Optional XInput Controller Play (No Steam Input)** — Enable `ControllerSupport = Enabled`, disable Steam Input, assign 1–2 Xbox/XInput controllers. | US3, `FR-009` | Each controller controls only its assigned game window via `citiescontrollermod` with zero Steam Input involvement. |
| **W5** | **Crash Recovery & Missing-Mod Diagnostics** — Force-close P2 mid-session and relaunch; separately test launching with CSM disabled. | `FR-010`, `FR-011`, `SC-004`, `SC-005` | Relaunch succeeds cleanly with no manual cleanup; disabling CSM produces a clear diagnostic in both the status badge and per-instance structured log within 5 seconds. |
| **W6** | **30-Minute Stability & Save Persistence** — Play cooperatively for 30 minutes, P1 saves city, close session, relaunch and reload save. | `SC-003` | Zero crashes; reloaded city preserves all roads, zones, and budgets edited by both players. |
