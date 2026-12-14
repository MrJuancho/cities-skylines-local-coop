# Cities: Skylines (2015) — Two-Player Local Co-Op Bridge

Play **Cities: Skylines (2015)** in **2-player local co-op** on a single Windows PC — either **1-monitor split-screen** (vertical or horizontal) or **2 monitors** — using **Nucleus Co-Op** as the multi-instance/input bridge, **CSM (*Cities: Skylines Multiplayer*)** over `127.0.0.1` for city synchronization, and the **CoopBridge Companion Mod** for automated local host/join, audio isolation, and split-screen ergonomics.

> **Strictly 2 Players (`MaxPlayers = 2`):** Designed around realistic single-PC CPU and RAM limits for running two Unity simulation instances simultaneously.

---

## Features

- **Standard Nucleus Co-Op Layouts:** Supports 1-monitor split-screen (horizontal or vertical) and 2-monitor full-screen play.
- **Paradox Launcher Bypass:** Launches `Cities.exe` directly for both Steam and Epic Games editions.
- **Safe, Isolated Co-Op Saves:** Player 1 gets a persistent, dedicated co-op saves directory inside Nucleus's isolated environment — your single-player cities remain untouched.
- **Automated Host & One-Click Join:**
  - **Player 1 (Host):** Starts or loads a city normally; CoopBridge automatically hosts the local CSM server on `127.0.0.1:<port>`.
  - **Player 2 (Client):** Clicks the preconfigured **"Join Local Co-Op"** button in the Main Menu — zero IP/port/username typing, with non-blocking feedback if Player 1 hasn't loaded a city yet and 1-click reconnect after disconnects.
- **Dual Keyboard & Mouse + Optional XInput Controller Support (No Steam Input):**
  - Works out of the box with 2 keyboards and 2 mice via ProtoInput fake cursors & focus hooks.
  - Optional XInput per-instance controller routing for community controller mods (such as `cherry-412/citiescontrollermod`) with Steam Input disabled.
- **Split-Screen Ergonomics:**
  - Curated local mods mode (`--noWorkshop` by default) to keep RAM usage low and guarantee 1:1 mod parity between both instances (optional toggle to enable Steam Workshop).
  - Player 2 audio muted by default to avoid double music/echo (can be disabled for dual headsets).
  - Pre-launch HUD scale presets (`Auto`, `Compact`, `Normal`) + discreet Co-Op status badge.

---

## Windows Installation Guide

### 1. Prerequisites
- **Cities: Skylines (2015)** on Windows (Steam or Epic Games).
- **Nucleus Co-Op** installed on Windows.
- Curated local mods (required):
  - **Harmony (`CitiesHarmony`)** — required by CSM.
  - **CSM (*Cities: Skylines Multiplayer*)** — download from [CitiesSkylinesMultiplayer/CSM Releases](https://github.com/CitiesSkylinesMultiplayer/CSM/releases).
  - **CoopBridge** — `CoopBridge.Core.dll` and `CoopBridge.Mod.dll` from this project's release package.
- *(Optional, for gamepads without Steam Input)*: **`citiescontrollermod`** (`cherry-412/citiescontrollermod`) + `XInputInterface.dll` next to `Cities.exe`. Disable Steam Input for Cities: Skylines in Steam settings.

### 2. Install the Handler & Curated Mods
1. Copy `CitiesSkylines_LocalCoop.js` into your Nucleus Co-Op `handlers/` folder.
2. Create a folder named `CoopMods` inside your main *Cities: Skylines* installation directory (e.g., `C:\Program Files (x86)\Steam\steamapps\common\Cities_Skylines\CoopMods\`).
3. Place the curated mod folders inside `CoopMods\`:
   ```text
   <Cities_Skylines>\CoopMods\
   ├── CitiesHarmony\
   ├── CSM\
   ├── CoopBridge\
   │   ├── CoopBridge.Core.dll
   │   └── CoopBridge.Mod.dll
   └── (optional) CitiesControllerMod\
   ```
   *(The Nucleus handler automatically mirrors `CoopMods` into both Player 1's and Player 2's isolated `Addons\Mods\` folders on launch so both instances always run an identical mod set.)*

### 3. Launch & Play
1. Open **Nucleus Co-Op**, select **Cities: Skylines**, assign **Player 1** and **Player 2** devices, and choose a 1-monitor split-screen or 2-monitor layout.
2. Adjust pre-launch options if desired:
   - **Steam Workshop Mods:** `Disabled` (recommended) or `Enabled`
   - **Split-Screen HUD Scale:** `Auto` (recommended), `Compact`, or `Normal`
   - **Mute Player 2 Audio:** `Enabled` (recommended) or `Disabled`
   - **Gamepad Support (XInput Mod):** `Disabled` (dual KB+M) or `Enabled` (routes XInput controllers per instance)
   - **Local CSM Port:** `4230` (default) or `4231` / `4232` / `4235`
3. Click **Play**. Once both windows are positioned, press **`End`** in Nucleus Co-Op to lock dual keyboard/mouse inputs to their respective windows.
4. On **Player 1**, start a new city or load a saved co-op city (to import an existing single-player save, copy its `.crp` file into Player 1's Nucleus `Saves` folder). CoopBridge automatically starts the local CSM host.
5. On **Player 2**, click **"Join Local Co-Op"** in the Main Menu.

---

## Troubleshooting

| Symptom | Cause & Fix |
| :--- | :--- |
| Status badge shows **`CSM mod is not installed or enabled`** | Ensure `CSM` and `CitiesHarmony` are inside `<Cities_Skylines>\CoopMods\` and enabled in Content Manager. |
| Player 2 sees **`Player 1 has not started hosting a city yet`** | Wait until Player 1 finishes loading into the city and its badge shows `Hosting`, then click **"Join Local Co-Op"** again. |
| **`Local CSM port 4230 is already in use`** | Change **Local CSM Port** in Nucleus Co-Op pre-launch options (e.g., to `4231` or `4235`) and relaunch. |
| Cursors fight across windows | Press **`End`** to lock ProtoInput inputs once both windows finish resizing. |
| High RAM usage or crashes on launch | Keep **Steam Workshop Mods** set to `Disabled` and lower texture/shadow quality inside each instance's graphics settings. |
| Need diagnostic logs | Check `coop-handler.log` and `coop-bridge.log` inside each player's isolated `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\` folder under `NucleusCoop\`. |

---

## Building from Source (Developers)

### Prerequisites
- **Node.js `>= 22`** (for TypeScript handler, Vitest TDD, and ES5 bundling).
- **`.NET 8 SDK`** (builds `CoopBridge.Core` for `net35;net8.0`, runs xUnit tests, and builds `CoopBridge.Mod` targeting `net35`).
- **Building final Windows mod DLLs against real CS1 binaries:** set `CS1_MANAGED_DIR` to `<Cities_Skylines>\Cities_Data\Managed` before running `dotnet build` or `./scripts/package-release.sh`. *(Without `CS1_MANAGED_DIR`, the project compiles cleanly against minimal compile-time stubs for Linux/CI verification.)*

### Commands
```bash
# 1. Handler typecheck, unit/contract tests & ES5 bundle
cd handler
npm install
npm run typecheck
npm run test:coverage
npm run build

# 2. Companion Mod tests & Release net35 build
cd ../mod
dotnet test CSLocalCoop.sln
dotnet build src/CoopBridge.Mod/CoopBridge.Mod.csproj -c Release

# 3. Assemble distributable Windows release folder
cd ..
./scripts/package-release.sh
```
