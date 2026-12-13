# Feature Specification: Two-Player Local Co-Op for Cities: Skylines

**Feature Branch**: `001-two-player-local-coop`

**Created**: 2026-12-13

**Status**: Draft

**Input**: User description: "Modo cooperativo local de 2 jugadores para Cities: Skylines (2015) usando Nucleus Co-Op como puente y el mod CSM para sincronización, en formato estándar de 1 pantalla (split-screen) o 2 pantallas. El Jugador 1 inicia/carga la partida y guarda en su sesión, y el Jugador 2 se une al host local como en CSM. Evaluar soporte de mando sin depender de Steam Input."

## Clarifications

### Session 2026-12-13

- Q: Should Player 1 use the existing single-player saves folder directly or a dedicated persistent co-op saves folder? → A: Dedicated persistent co-op saves folder for Player 1; single-player saves remain untouched and users copy existing cities manually if desired.
- Q: How should required mods be loaded during a co-op session? → A: Curated local mods folder by default (Steam Workshop disabled for stability, lower RAM, and Steam/Epic compatibility), with an optional pre-launch toggle to enable Steam Workshop.
- Q: How should audio behave across the two simultaneous instances? → A: Mute Player 2's instance audio by default so Player 1 outputs city music and ambience without echo, while allowing manual override if players use separate audio outputs.
- Q: What concrete split-screen HUD adjustment must be provided for single-monitor play? → A: Pre-launch HUD scale preset (`Auto` based on window size, `Compact`, or `Normal 100%`) plus a discreet in-game Co-Op status indicator showing player role and connection state.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Launch and Play Two Isolated Instances Side-by-Side (Priority: P1)

Two players on the same PC open Nucleus Co-Op, select the *Cities: Skylines* local co-op entry,
assign their input devices to Player 1 and Player 2, choose either a single-monitor split-screen
layout (horizontal or vertical) or a dual-monitor layout, and click Play. Two independent game
windows launch directly into the game (skipping manual launcher friction), resize and position
cleanly into the chosen layout, and allow both players to move their cursors and interact with
their own windows simultaneously without stealing focus or pausing the other window.

**Why this priority**: Without two cleanly launched, positioned, focus-independent game windows on
one PC, no local cooperative play is possible. This is the foundational value slice.

**Independent Test**: Launch a 2-player session from Nucleus Co-Op in both 1-monitor split-screen
and 2-monitor layouts; verify both game windows reach the main menu independently, accept
simultaneous input on their assigned devices, and close cleanly without leaving stray background
processes or corrupted user settings.

**Acceptance Scenarios**:

1. **Given** Nucleus Co-Op is configured for *Cities: Skylines* with two players assigned on a
   single monitor, **When** the players launch the session, **Then** two separate game windows open
   and arrange themselves cleanly into the selected split-screen layout without overlapping taskbars
   or losing borders unexpectedly.
2. **Given** two monitors are connected and each player is assigned to a separate monitor, **When**
   the players launch the session, **Then** each player's game window fills its assigned monitor
   independently.
3. **Given** both game windows are running, **When** Player 1 and Player 2 move their pointers,
   click menus, or pan their cameras at the same time, **Then** each window responds exclusively to
   its assigned player's input without pausing or taking focus away from the other window.
4. **Given** a user attempts to configure more than 2 players, **When** inspecting the launcher
   setup, **Then** the session is strictly capped at 2 players (Host and Client).

---

### User Story 2 - Seamless Local Host-and-Join Session Flow (Priority: P1)

Once both game instances are open, Player 1 starts a new city or loads an existing saved city and
hosts the local cooperative session. Player 2 joins Player 1's local session over the same machine
without manually typing IP addresses, ports, or conflicting usernames. Both players build, zone,
and manage the shared city simultaneously, and Player 1 saves the city progress normally in their
own save library.

**Why this priority**: Manual networking setup (finding ports, avoiding username collisions,
navigating nested multiplayer menus on a narrow split-screen window) is the biggest usability
barrier to couch co-op. Streamlining the Host + Client connection makes the two instances behave
like a cohesive local co-op mode.

**Independent Test**: Start a 2-player session, have Player 1 load a city and start hosting, and
verify Player 2 enters the same live city with a distinct player name, both players' building
actions synchronize in real time, and Player 1 can save and later reload the shared city.

**Acceptance Scenarios**:

1. **Given** both instances have started from a local co-op launch, **When** Player 1 starts a new
   map or loads a saved city, **Then** Player 1's instance automatically prepares and exposes a
   local multiplayer host session on the machine with a distinct Host player identity.
2. **Given** Player 1 is actively hosting a city, **When** Player 2 clicks the preconfigured
   one-click "Join Local Co-Op" action in Player 2's main menu, **Then** Player 2 connects to
   Player 1's city without manually entering a server address, port, or player name.
3. **Given** both players are connected to the same city, **When** Player 1 builds a road and
   Player 2 zones a residential area simultaneously, **Then** both changes appear in both windows
   and are persisted when Player 1 saves the city.
4. **Given** Player 2 closes or disconnects during play, **When** Player 1 continues and saves the
   city, **Then** Player 1's session remains intact and Player 2 can use the same one-click "Join
   Local Co-Op" action to rejoin the running local host without restarting Player 1's city.

---

### User Story 3 - Input Flexibility Including Gamepad Option Without Steam Input (Priority: P2)

Players can play with their preferred combination of local input devices—such as two keyboards and
mice, one keyboard-and-mouse plus one controller, or two controllers—without relying on Steam Input
(which frequently breaks or conflicts across multi-instance local co-op sessions).

**Why this priority**: Many local co-op players play on a couch or TV with at least one controller,
and avoiding Steam Input eliminates a major source of flaky behavior. Separating input modes into
P2 lets core dual keyboard-and-mouse co-op ship first if controller integration requires extra work.

**Independent Test**: Assign the target input combination (e.g., KB+M for Player 1 and controller
for Player 2, or two controllers) in Nucleus Co-Op, launch a 2-player session, and verify each
player can pan/zoom the camera, select tools, and place roads or buildings independently without
Steam Input enabled.

**Acceptance Scenarios**:

1. **Given** two keyboards and two mice are assigned to Player 1 and Player 2, **When** both
   players interact with their windows, **Then** each player has an independent visible cursor and
   keyboard control isolated to their own instance.
2. **Given** a player assigns a standard gamepad instead of a mouse and keyboard with Steam Input
   disabled and an optional community controller mod installed, **When** the session runs, **Then**
   each gamepad is routed exclusively to its assigned player's instance so controller play works
   without Steam Input interference.

---

### User Story 4 - Split-Screen Ergonomics and Resource-Conscious Play (Priority: P3)

When playing on a single monitor (split-screen) or mid-range hardware, the session applies sensible
per-instance defaults so both players can read menus comfortably in narrow aspect ratios and keep
system memory and processor load manageable during simultaneous play.

**Why this priority**: Running two *Cities: Skylines* instances on one PC is hardware-intensive and
half-screen aspect ratios can crowd the game's standard HUD. These ergonomics make long play
sessions genuinely enjoyable once core launch and multiplayer connectivity work.

**Independent Test**: Launch a 1-monitor vertical split-screen session (e.g., 960x1080 per player)
and verify both players can access primary build menus, read key city indicators, and launch with
synchronized, lean configuration profiles.

**Acceptance Scenarios**:

1. **Given** a single-monitor split-screen layout with narrow window dimensions and the HUD scale
   preset set to `Auto` or `Compact`, **When** both instances load into a city, **Then** the global
   HUD scales according to the selected preset so essential build tools remain usable without
   clipping, and each window displays a discreet Co-Op status indicator showing player role and
   connection state.
2. **Given** a dual-monitor or high-resolution display where the user selects the `Normal (100%)`
   HUD scale preset before launching, **When** both instances load, **Then** the game retains 100%
   native UI scaling while still showing the discreet Co-Op status indicator.
3. **Given** a session is launched repeatedly or recovered after an unexpected crash of one
   instance, **When** the players start a new local co-op session, **Then** stale session metadata
   or previous temporary state is cleaned up automatically and the session starts cleanly.
4. **Given** both instances are running with default audio settings, **When** the city loads and
   plays music and ambience, **Then** Player 1 outputs full game audio while Player 2's instance
   audio is muted by default to avoid echo, and Player 2 can still manually override/unmute audio
   when using separate headsets.

---

### Edge Cases

- **Player 2 clicks "Join Local Co-Op" before Player 1 loads a city:** Player 2's instance MUST
  display a clear, non-blocking status message ("Player 1 has not started hosting a city yet —
  load a city on Player 1 and click Join Local Co-Op again") instead of freezing or showing a
  cryptic network error.
- **Port already occupied on the local machine:** If the default local session port is busy, the
  session MUST either select an available fallback port shared consistently with both instances or
  report a clear, actionable diagnostic message.
- **Crash or abrupt exit of one instance:** Closing or crashing one window MUST NOT corrupt Player
  1's saved cities, leave permanent broken links in the game directory, or prevent the next session
  from starting cleanly.
- **Missing prerequisite (multiplayer mod not installed or disabled):** If the required multiplayer
  synchronization mod is missing or disabled in either instance, the session MUST surface a clear
  diagnostic message telling the user what is missing instead of failing silently.
- **Mismatched mod lists between instances:** Both instances MUST see an identical mod and asset
  set so synchronization does not fail on join due to version or content mismatch.
- **Paradox Launcher interference:** Launching two instances MUST bypass or prevent the intermediary
  game launcher from blocking the second instance or stealing window focus.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST launch and manage strictly **2 concurrent instances** (1 Host for
  Player 1 and 1 Client for Player 2) of *Cities: Skylines (2015)* through Nucleus Co-Op, enforcing
  a maximum player cap of 2.
- **FR-002**: The system MUST support both standard single-monitor split-screen layouts (horizontal
  and vertical) and dual-monitor layouts (one window per monitor), resizing and positioning each
  window cleanly.
- **FR-003**: The system MUST keep both game instances active and responsive simultaneously so
  neither window pauses or drops inputs when the other player interacts with their window.
- **FR-004**: The system MUST isolate per-instance runtime state (player identity, configuration,
  and logs) so the two instances never overwrite each other's active files, and MUST load a curated
  local mods set (disabling Steam Workshop content by default for low RAM usage, identical mod
  parity, and Steam/Epic compatibility) while offering an optional pre-launch setting to enable
  Steam Workshop content.
- **FR-005**: The system MUST provide Player 1 with a dedicated, persistent co-op saves directory
  separate from the user's single-player saves directory so Player 1 can start new cities, load
  saved co-op cities, and save progress without risking accidental modification or corruption of
  single-player saves (users can manually copy an existing city into the co-op saves folder if
  desired).
- **FR-006**: The system MUST pass a validated, versioned per-instance launch configuration from
  the launcher bridge to each game instance identifying its role (Host or Client), unique player
  name, local connection port, and display layout hints.
- **FR-007**: When Player 1 loads into a city, the Host instance MUST automatically start or expose
  the local multiplayer session on the configured local port without requiring manual IP/port entry.
- **FR-008**: Player 2's main menu MUST provide a dedicated, preconfigured one-click "Join Local
  Co-Op" action that connects to Player 1's local session using the shared session configuration
  (local address, port, and Player 2 identity) without manual entry, allowing Player 2 to adjust
  local settings before joining or reconnect after a disconnect.
- **FR-009**: The system MUST support independent dual keyboard-and-mouse input out of the box and
  MUST provide optional gamepad support without Steam Input by routing each assigned controller
  exclusively to its own game instance for compatibility with an external community controller mod
  (such as `citiescontrollermod`).
- **FR-010**: Both the launcher bridge and the in-game companion experience MUST produce clear,
  per-instance diagnostic logs recording instance role, connection port, lifecycle transitions, and
  actionable errors (such as missing multiplayer mod or port conflicts).
- **FR-011**: Re-launching a session after normal exit or after an unexpected crash MUST be
  idempotent, cleaning up stale session markers or temporary files so subsequent launches succeed
  without manual cleanup.
- **FR-012**: The system MUST offer a pre-launch HUD scale preset (`Auto` calculated from window
  dimensions, `Compact`, or `Normal 100%`) applied per instance, and the in-game companion
  experience MUST display a discreet Co-Op status indicator showing the instance's role (Host or
  Client) and current connection state.
- **FR-013**: The system MUST mute Player 2's instance audio by default so Player 1 serves as the
  primary audio source without overlapping music or echo, while permitting users to unmute or
  override audio output if using separate headsets.

### Key Entities *(include if feature involves data)*

- **Co-Op Session Manifest**: Represents the shared launch agreement for a single 2-player session,
  including schema version, session identifier, local connection port, display layout mode,
  Steam Workshop enablement flag (off by default), and selected HUD scale preset (`Auto`,
  `Compact`, or `Normal`).
- **Player Instance Profile**: Represents one of the two active players, capturing player slot
  (Player 1 or Player 2), role (Host or Client), unique display name, isolated user data location,
  window bounds, and assigned input mode.
- **Session Connection State**: Represents the live lifecycle state of each instance's local
  multiplayer handshake (`Initializing`, `WaitingForCityLoad` for Host, `Hosting`, `ReadyToJoin`
  for Client, `Connecting`, `Connected`, `Disconnected`, `Error`) along with a human-readable
  diagnostic reason when not connected.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Two players can go from clicking Play in Nucleus Co-Op to both being inside the same
  synchronized city (after Player 1 picks or loads a map) in under 3 minutes with zero manual IP
  address or port typing.
- **SC-002**: 100% of simultaneous input actions (camera panning, cursor movement, road placement,
  and zoning) performed by Player 1 and Player 2 are delivered exclusively to the intended player's
  window with zero unintended cross-window input bleed.
- **SC-003**: A 30-minute continuous 2-player local co-op session completes without crash or manual
  intervention, and Player 1's saved city reloads accurately with all changes made by both players.
- **SC-004**: Starting, stopping, force-closing one instance, and relaunching a fresh 2-player
  session succeeds cleanly on the next attempt 100% of the time without manual file cleanup.
- **SC-005**: When a prerequisite is missing (e.g., multiplayer mod disabled) or a port conflict
  occurs, the user receives a clear, self-explanatory error message identifying the cause within
  5 seconds of startup or connection attempt.

## Assumptions

- Both players play on a single Windows PC running *Cities: Skylines (2015)* (Steam or Epic Games
  PC release) with Nucleus Co-Op installed.
- The *Cities: Skylines Multiplayer (CSM)* mod (and its standard dependency, Harmony) is used for
  in-game city synchronization over the local machine; this project orchestrates and automates that
  experience rather than replacing CSM's simulation synchronization.
- Gamepad play without Steam Input relies on players installing a compatible community controller
  mod (such as `citiescontrollermod`); the local co-op launcher ensures per-instance controller
  routing so each player's gamepad reaches only their assigned window.
- Players have sufficient PC hardware (CPU and RAM) to run 2 simultaneous *Cities: Skylines*
  instances using the default curated local mod list; enabling the optional Steam Workshop toggle
  with heavy collections may increase memory usage or cause synchronization issues outside this
  project's control.
- Support for 3 or more players is explicitly out of scope per the project Constitution (`MaxPlayers
  = 2`).
- Online remote co-op across different PCs is out of scope; this feature focuses exclusively on
  same-PC local cooperative play.
