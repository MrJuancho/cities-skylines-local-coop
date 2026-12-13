# Contract: Nucleus Co-Op Handler (`CitiesSkylines_LocalCoop.js`)

**Version**: `1.0.0`  
**Build Output**: `handler/dist/CitiesSkylines_LocalCoop.js` (self-contained ES5 IIFE)  
**Target Game**: *Cities: Skylines (2015)* (`Cities.exe`, Steam AppID `255710`, Steam or Epic Games)

---

## 1. Handler Metadata & Hard Limits

| Property | Value | Requirement |
| :--- | :--- | :--- |
| `Game.GameName` | `"Cities: Skylines"` | Standard Nucleus display title |
| `Game.ExecutableName` | `"Cities.exe"` | Bypasses Paradox Launcher (`Edge Case`) |
| `Game.SteamID` | `"255710"` | Official CS1 AppID |
| `Game.MaxPlayers` | `2` | Hard cap (Constitution Principle VI, `FR-001`) |
| `Game.MaxPlayersOneMonitor` | `2` | 1-monitor split-screen support (`FR-002`) |
| `Game.UseNucleusEnvironment` | `true` | Isolates `%LOCALAPPDATA%` per player (`FR-004`, `FR-005`) |
| `Game.SupportsMultipleKeyboardsAndMice` | `true` | Dual KB+M out of the box (`FR-009`) |

---

## 2. User-Facing Pre-Launch Options (`Game.AddOption`)

| Option Key | UI Label | Allowed Values | Default |
| :--- | :--- | :--- | :--- |
| `SteamWorkshop` | Steam Workshop Mods | `["Disabled", "Enabled"]` | `"Disabled"` (`FR-004`) |
| `HudScalePreset` | Split-Screen HUD Scale | `["Auto", "Compact", "Normal"]` | `"Auto"` (`FR-012`) |
| `MutePlayer2Audio` | Mute Player 2 Audio | `["Enabled", "Disabled"]` | `"Enabled"` (`FR-013`) |
| `ControllerSupport` | Gamepad Support (XInput Mod) | `["Disabled", "Enabled"]` | `"Disabled"` (`FR-009`) |
| `LocalPort` | Local CSM Port | `["4230", "4231", "4232", "4235"]` | `"4230"` (`Edge Case: Port`) |

---

## 3. CLI Arguments Passed to `Cities.exe`

Generated deterministically by `handler/src/core/launch-args-builder.ts`:

- Always included:
  - `-popupwindow`
  - `-screen-width <windowWidth>`
  - `-screen-height <windowHeight>`
  - `-coop-manifest "<isolatedLocalAppData>\Colossal Order\Cities_Skylines\coop-session.json"`
- Conditionally included:
  - `--noWorkshop` when `SteamWorkshop == "Disabled"` (default).

---

## 4. Isolated Filesystem Layout (Per Player)

Under `Game.UseNucleusEnvironment = true`:
- **Player 1 (`slot = 0`, Host):**
  - Persistent Co-Op Saves: `<NucleusEnv P1>\AppData\Local\Colossal Order\Cities_Skylines\Saves\` (never touches real single-player saves).
  - Manifest: `<NucleusEnv P1>\AppData\Local\Colossal Order\Cities_Skylines\coop-session.json` (overwritten atomically on every launch — idempotent per `FR-011`).
  - Curated Local Mods: `<NucleusEnv P1>\AppData\Local\Colossal Order\Cities_Skylines\Addons\Mods\` (symlinked/mirrored from shared curated folder so P1 and P2 match 1:1).
- **Player 2 (`slot = 1`, Client):**
  - Isolated Config/Logs/Saves: `<NucleusEnv P2>\AppData\Local\Colossal Order\Cities_Skylines\`.
  - Manifest: `<NucleusEnv P2>\AppData\Local\Colossal Order\Cities_Skylines\coop-session.json`.
  - Same shared curated `Addons\Mods\` mirror.

---

## 5. ProtoInput & XInput Routing Matrix

| Setting | Dual KB+M (`ControllerSupport = Disabled`) | Gamepad Mode (`ControllerSupport = Enabled`) |
| :--- | :--- | :--- |
| `FocusHooks` | `true` | `true` |
| `GetCursorPosHook` / `SetCursorPosHook` | `true` | `true` |
| `DrawFakeCursor` | `true` | `true` (allows hybrid P1 KB+M + P2 Gamepad) |
| `RawInputFilter` / `MouseActivateFilter` | `true` | `true` |
| `XinputHook` / `Hook.XInputEnabled` | `false` | `true` (isolates XInput per instance; Steam Input OFF) |
