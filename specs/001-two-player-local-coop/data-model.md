# Data Model: Two-Player Local Co-Op for Cities: Skylines

**Feature**: `001-two-player-local-coop`  
**Date**: 2026-12-13  
**Schema Version**: `1.0.0`

All domain structures follow UB-mode **Type System Discipline** and **Boundary Discipline**: external
data is parsed once at the boundary into validated immutable structures where illegal states (such
as `playerSlot > 1`, mismatched `slot`/`role`, or out-of-range ports) are unrepresentable.

---

## 1. Entities & Invariants

### 1.1 `CoOpSessionManifest` (Persisted per instance as `coop-session.json`)

Represents the single versioned launch agreement written by the Nucleus Co-Op Handler and consumed
by the Companion Mod for one of the two player instances.

| Field | Type | Constraints / Invariants |
| :--- | :--- | :--- |
| `schemaVersion` | `string` | MUST equal `"1.0.0"` (SemVer major must match supported contract version). |
| `sessionId` | `string` | Non-empty opaque identifier shared across both instances of the same launch (`^[a-zA-Z0-9_-]{4,64}$`). |
| `player` | `PlayerInstanceProfile` | Required; encodes strict 2-player invariants below. |
| `network` | `LocalNetworkEndpoint` | Required; local loopback endpoint shared by Host and Client. |
| `display` | `DisplayLayoutConfig` | Required; window geometry and HUD scale preference. |
| `audio` | `AudioConfig` | Required; per-instance default mute policy. |
| `mods` | `ModProfileConfig` | Required; Steam Workshop enablement flag. |
| `input` | `InputProfileConfig` | Required; dual KB+M vs optional XInput controller flag. |

---

### 1.2 `PlayerInstanceProfile`

| Field | Type | Constraints / Invariants |
| :--- | :--- | :--- |
| `slot` | `0 \| 1` | Strictly binary (`0` = Player 1, `1` = Player 2). Enforces `MaxPlayers = 2` (Constitution Principle VI). |
| `role` | `"host" \| "client"` | Invariant: `slot === 0` MUST map to `"host"`; `slot === 1` MUST map to `"client"`. |
| `name` | `string` | Trimmed non-empty username (`1..32` chars, e.g. `"Player1"` / `"Player2"`). Host and Client names MUST differ. |

---

### 1.3 `LocalNetworkEndpoint`

| Field | Type | Constraints / Invariants |
| :--- | :--- | :--- |
| `hostAddress` | `string` | MUST equal `"127.0.0.1"` (same-PC local co-op only). |
| `port` | `integer` | MUST be in `[1024, 65535]`. Default: `4230` (CSM standard UDP port). |

---

### 1.4 `DisplayLayoutConfig`

| Field | Type | Constraints / Invariants |
| :--- | :--- | :--- |
| `layoutMode` | `"split_horizontal" \| "split_vertical" \| "dual_monitor"` | Inferred from Nucleus window geometry / monitor assignment. |
| `windowWidth` | `integer` | Positive integer (`>= 640`). |
| `windowHeight` | `integer` | Positive integer (`>= 480`). |
| `hudScalePreset` | `"auto" \| "compact" \| "normal"` | User-selected pre-launch preset (`"auto"` default). |

**Derived HUD Scale Rule (`HudScaleCalculator`):**
- `"normal"` → `1.00f`
- `"compact"` → `0.80f`
- `"auto"`:
  - If `layoutMode == "dual_monitor"` → `1.00f`
  - Otherwise (single-monitor split-screen): `clamp(min(windowWidth / 1920f, windowHeight / 1080f), 0.75f, 1.00f)` rounded to 2 decimal places.

---

### 1.5 `AudioConfig`, `ModProfileConfig`, `InputProfileConfig`

- **`AudioConfig`**:
  - `muteInstance`: `boolean` (default: `false` for Host / `slot 0`, `true` for Client / `slot 1` per `FR-013`).
- **`ModProfileConfig`**:
  - `steamWorkshopEnabled`: `boolean` (default: `false` per `FR-004`).
- **`InputProfileConfig`**:
  - `controllerXInputEnabled`: `boolean` (default: `false`; `true` enables ProtoInput XInput per-instance routing for community controller mods per `FR-009`).

---

### 1.6 `SessionConnectionState` & `BridgeErrorCode` (Runtime State in `CoopBridge.Core`)

**`SessionConnectionState` Enum:**
- `Initializing` — Mod loaded, awaiting manifest validation.
- `WaitingForCityLoad` — Host (`slot 0`) is in main menu waiting for Player 1 to start/load a city.
- `Hosting` — Host (`slot 0`) has active CSM server bound on `127.0.0.1:<port>`.
- `ReadyToJoin` — Client (`slot 1`) is in main menu with one-click `"Join Local Co-Op"` enabled.
- `Connecting` — Client (`slot 1`) has invoked `JoinHost` and is completing local handshake.
- `Connected` — Client (`slot 1`) is actively synchronized inside Player 1's city.
- `Disconnected` — Previously `Hosting` or `Connected`, now returned to menu or disconnected cleanly.
- `Error` — Non-recoverable startup/bridge diagnostic with explicit `BridgeErrorCode` and human-readable message.

**`BridgeErrorCode` Enum:**
- `None`
- `ManifestMissing`
- `ManifestInvalid`
- `SchemaVersionUnsupported`
- `MultiplayerModMissing` (CSM absent or disabled)
- `PortInUse`
- `HostNotReady` (Player 2 clicked Join before Player 1 finished hosting)
- `ConnectionFailed`

---

## 2. State Transitions (`CoopSessionCoordinator`)

### Host Lifecycle (`slot = 0`, `role = "host"`)

```text
Initializing
  ├─ [Invalid/Missing Manifest] ──────────────► Error (ManifestMissing / ManifestInvalid / SchemaVersionUnsupported)
  ├─ [CSM Unavailable] ───────────────────────► Error (MultiplayerModMissing)
  └─ [Valid Manifest + CSM Available] ────────► WaitingForCityLoad
        └─ [OnCityLoaded] ────────────────────► StartHost(port, name)
              ├─ [Success] ───────────────────► Hosting
              │     ├─ [OnCityUnloaded] ──────► Disconnected ──► WaitingForCityLoad
              │     └─ [Bridge Error] ────────► Error (ConnectionFailed)
              └─ [Port In Use] ───────────────► Error (PortInUse)
```

### Client Lifecycle (`slot = 1`, `role = "client"`)

```text
Initializing
  ├─ [Invalid/Missing Manifest] ──────────────► Error (ManifestMissing / ManifestInvalid / SchemaVersionUnsupported)
  ├─ [CSM Unavailable] ───────────────────────► Error (MultiplayerModMissing)
  └─ [Valid Manifest + CSM Available] ────────► ReadyToJoin ("Join Local Co-Op" button active)
        └─ [User Clicks "Join Local Co-Op"] ──► Connecting -> JoinHost("127.0.0.1", port, name)
              ├─ [Success] ───────────────────► Connected
              │     └─ [Disconnect / Exit] ───► Disconnected ──► ReadyToJoin (rejoinable with 1 click)
              ├─ [Host Not Ready] ────────────► ReadyToJoin (non-blocking notice: "Player 1 has not started hosting yet...")
              └─ [Fatal Bridge Error] ────────► Error (ConnectionFailed)
```

---

## 3. Structured Log Event Model (`FR-010`)

Both Handler and Companion Mod emit single-line key-value structured logs:

```text
[2026-12-13T10:15:02Z] [CoopBridge] instance=P2 role=client session=s-abc123 port=4230 state=ReadyToJoin event=JoinClicked detail="Connecting to 127.0.0.1:4230"
```

Required fields in every log entry: `timestamp`, `component` (`NucleusHandler` | `CoopBridge`), `instance` (`P1` | `P2`), `role`, `session`, `port`, `state`, `event`, and optional `errorCode` / `detail`.
