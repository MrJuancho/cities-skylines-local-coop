import {
  LOOPBACK_HOST,
  MANIFEST_SCHEMA_VERSION,
  MAX_PLAYER_NAME_LENGTH,
  MAX_PORT,
  MIN_PORT,
  MIN_WINDOW_HEIGHT,
  MIN_WINDOW_WIDTH,
  SESSION_ID_PATTERN,
  type AudioConfig,
  type CoOpSessionManifest,
  type DisplayLayoutConfig,
  type HandlerOptions,
  type HudScalePreset,
  type InputProfileConfig,
  type LayoutMode,
  type LocalNetworkEndpoint,
  type ManifestValidationErrorCode,
  type ModProfileConfig,
  type PlayerInstanceProfile,
  type PlayerSlot,
  type ValidationResult,
  type WindowBounds,
} from "./types";

const VALID_LAYOUT_MODES: readonly LayoutMode[] = [
  "split_horizontal",
  "split_vertical",
  "dual_monitor",
];

const VALID_HUD_PRESETS: readonly HudScalePreset[] = [
  "auto",
  "compact",
  "normal",
];

const PROFILE_SUBPATH = "AppData\\Local\\Colossal Order\\Cities_Skylines";

export interface InstancePaths {
  readonly profileRoot: string;
  readonly manifestPath: string;
  readonly logPath: string;
  readonly targetModsDir: string;
  readonly sharedModsSourceDir: string;
}

export interface LaunchSessionTracker {
  resolveForSlot(slot: PlayerSlot): string;
}

export interface BuildManifestInput {
  readonly slot: PlayerSlot;
  readonly sessionId: string;
  readonly bounds: WindowBounds;
  readonly options: HandlerOptions;
  readonly nickname?: string;
}

function fail<T>(
  errorCode: ManifestValidationErrorCode,
  message: string
): ValidationResult<T> {
  return { ok: false, errorCode, message };
}

function isPlainObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isWholeInteger(value: unknown): value is number {
  return typeof value === "number" && isFinite(value) && Math.floor(value) === value;
}

function containsString<T extends string>(list: readonly T[], candidate: unknown): candidate is T {
  return typeof candidate === "string" && list.indexOf(candidate as T) !== -1;
}

function isValidPlayerName(name: unknown): name is string {
  return (
    typeof name === "string" &&
    name.length >= 1 &&
    name.length <= MAX_PLAYER_NAME_LENGTH &&
    name.trim() === name
  );
}

function parsePlayer(raw: unknown): ValidationResult<PlayerInstanceProfile> {
  if (!isPlainObject(raw)) {
    return fail("ManifestInvalid", "Missing or invalid 'player' section.");
  }

  const slot = raw.slot;
  if (slot !== 0 && slot !== 1) {
    return fail("ManifestInvalid", "player.slot must be 0 or 1 (MaxPlayers = 2).");
  }

  const expectedRole = slot === 0 ? "host" : "client";
  if (raw.role !== expectedRole) {
    return fail(
      "ManifestInvalid",
      `player.role must be '${expectedRole}' for slot ${slot}.`
    );
  }

  if (!isValidPlayerName(raw.name)) {
    return fail(
      "ManifestInvalid",
      "player.name must be a trimmed non-empty string of 1..32 characters."
    );
  }

  return { ok: true, value: { slot, role: expectedRole, name: raw.name } };
}

function parseNetwork(raw: unknown): ValidationResult<LocalNetworkEndpoint> {
  if (!isPlainObject(raw)) {
    return fail("ManifestInvalid", "Missing or invalid 'network' section.");
  }

  if (raw.hostAddress !== LOOPBACK_HOST) {
    return fail("ManifestInvalid", `network.hostAddress must be '${LOOPBACK_HOST}'.`);
  }

  if (!isWholeInteger(raw.port) || raw.port < MIN_PORT || raw.port > MAX_PORT) {
    return fail(
      "ManifestInvalid",
      `network.port must be an integer between ${MIN_PORT} and ${MAX_PORT}.`
    );
  }

  return { ok: true, value: { hostAddress: LOOPBACK_HOST, port: raw.port } };
}

function parseDisplay(raw: unknown): ValidationResult<DisplayLayoutConfig> {
  if (!isPlainObject(raw)) {
    return fail("ManifestInvalid", "Missing or invalid 'display' section.");
  }

  if (!containsString(VALID_LAYOUT_MODES, raw.layoutMode)) {
    return fail("ManifestInvalid", "display.layoutMode is invalid.");
  }

  if (!isWholeInteger(raw.windowWidth) || raw.windowWidth < MIN_WINDOW_WIDTH) {
    return fail(
      "ManifestInvalid",
      `display.windowWidth must be an integer >= ${MIN_WINDOW_WIDTH}.`
    );
  }

  if (!isWholeInteger(raw.windowHeight) || raw.windowHeight < MIN_WINDOW_HEIGHT) {
    return fail(
      "ManifestInvalid",
      `display.windowHeight must be an integer >= ${MIN_WINDOW_HEIGHT}.`
    );
  }

  if (!containsString(VALID_HUD_PRESETS, raw.hudScalePreset)) {
    return fail("ManifestInvalid", "display.hudScalePreset is invalid.");
  }

  return {
    ok: true,
    value: {
      layoutMode: raw.layoutMode,
      windowWidth: raw.windowWidth,
      windowHeight: raw.windowHeight,
      hudScalePreset: raw.hudScalePreset,
    },
  };
}

function parseBooleanSection<K extends string>(
  raw: unknown,
  sectionName: string,
  fieldName: K
): ValidationResult<Record<K, boolean>> {
  if (!isPlainObject(raw) || typeof raw[fieldName] !== "boolean") {
    return fail("ManifestInvalid", `${sectionName}.${fieldName} must be a boolean.`);
  }
  return {
    ok: true,
    value: { [fieldName]: raw[fieldName] } as Record<K, boolean>,
  };
}

interface ManifestFlagSections {
  readonly audio: AudioConfig;
  readonly mods: ModProfileConfig;
  readonly input: InputProfileConfig;
}

function parseFlagSections(
  raw: Record<string, unknown>
): ValidationResult<ManifestFlagSections> {
  const audio = parseBooleanSection(raw.audio, "audio", "muteInstance");
  if (!audio.ok) return audio;

  const mods = parseBooleanSection(raw.mods, "mods", "steamWorkshopEnabled");
  if (!mods.ok) return mods;

  const input = parseBooleanSection(raw.input, "input", "controllerXInputEnabled");
  if (!input.ok) return input;

  return {
    ok: true,
    value: {
      audio: audio.value as AudioConfig,
      mods: mods.value as ModProfileConfig,
      input: input.value as InputProfileConfig,
    },
  };
}

function parseManifestHeader(
  raw: Record<string, unknown>
): ValidationResult<{ readonly sessionId: string }> {
  if (raw.schemaVersion !== MANIFEST_SCHEMA_VERSION) {
    return fail(
      "SchemaVersionUnsupported",
      `Unsupported schemaVersion '${String(raw.schemaVersion)}'; expected '${MANIFEST_SCHEMA_VERSION}'.`
    );
  }

  if (typeof raw.sessionId !== "string" || !SESSION_ID_PATTERN.test(raw.sessionId)) {
    return fail("ManifestInvalid", "sessionId must match ^[a-zA-Z0-9_-]{4,64}$.");
  }

  return { ok: true, value: { sessionId: raw.sessionId } };
}

export function validateSessionManifest(
  raw: unknown
): ValidationResult<CoOpSessionManifest> {
  if (!isPlainObject(raw)) {
    return fail("ManifestInvalid", "Manifest root must be a JSON object.");
  }

  const header = parseManifestHeader(raw);
  if (!header.ok) return header;

  const player = parsePlayer(raw.player);
  if (!player.ok) return player;

  const network = parseNetwork(raw.network);
  if (!network.ok) return network;

  const display = parseDisplay(raw.display);
  if (!display.ok) return display;

  const flags = parseFlagSections(raw);
  if (!flags.ok) return flags;

  return {
    ok: true,
    value: {
      schemaVersion: MANIFEST_SCHEMA_VERSION,
      sessionId: header.value.sessionId,
      player: player.value,
      network: network.value,
      display: display.value,
      audio: flags.value.audio,
      mods: flags.value.mods,
      input: flags.value.input,
    },
  };
}

export function inferLayoutMode(bounds: WindowBounds): LayoutMode {
  if (bounds.isDualMonitor) {
    return "dual_monitor";
  }
  if (bounds.width < bounds.monitorWidth) {
    return "split_vertical";
  }
  return "split_horizontal";
}

export function createLaunchSessionTracker(
  generateId: () => string
): LaunchSessionTracker {
  let activeSessionId: string | null = null;

  return {
    resolveForSlot(slot: PlayerSlot): string {
      if (slot === 0 || activeSessionId === null) {
        activeSessionId = generateId();
      }
      return activeSessionId;
    },
  };
}

function resolveDistinctPlayerName(slot: PlayerSlot, rawNickname?: string): string {
  const defaultName = slot === 0 ? "Player1" : "Player2";
  const trimmed = typeof rawNickname === "string" ? rawNickname.trim() : "";

  if (trimmed.length === 0) {
    return defaultName;
  }

  const base = trimmed.slice(0, MAX_PLAYER_NAME_LENGTH - 3);
  return slot === 0 ? trimmed.slice(0, MAX_PLAYER_NAME_LENGTH) : `${base}_P2`;
}

export function buildInstanceManifest(
  input: BuildManifestInput
): ValidationResult<CoOpSessionManifest> {
  const role = input.slot === 0 ? "host" : "client";
  const candidate: CoOpSessionManifest = {
    schemaVersion: MANIFEST_SCHEMA_VERSION,
    sessionId: input.sessionId,
    player: {
      slot: input.slot,
      role,
      name: resolveDistinctPlayerName(input.slot, input.nickname),
    },
    network: {
      hostAddress: LOOPBACK_HOST,
      port: input.options.localPort,
    },
    display: {
      layoutMode: inferLayoutMode(input.bounds),
      windowWidth: Math.floor(input.bounds.width),
      windowHeight: Math.floor(input.bounds.height),
      hudScalePreset: input.options.hudScalePreset,
    },
    audio: {
      muteInstance: input.slot === 1 ? input.options.mutePlayer2Audio : false,
    },
    mods: {
      steamWorkshopEnabled: input.options.steamWorkshopEnabled,
    },
    input: {
      controllerXInputEnabled: input.options.controllerXInputEnabled,
    },
  };

  return validateSessionManifest(candidate);
}

function trimTrailingSlash(pathValue: string): string {
  return pathValue.replace(/[\\/]+$/, "");
}

export function resolveInstancePaths(
  environmentPlayerRoot: string,
  sharedModsSourceDir: string
): InstancePaths {
  const profileRoot = `${trimTrailingSlash(environmentPlayerRoot)}\\${PROFILE_SUBPATH}`;
  return {
    profileRoot,
    manifestPath: `${profileRoot}\\coop-session.json`,
    logPath: `${profileRoot}\\coop-handler.log`,
    targetModsDir: `${profileRoot}\\Addons\\Mods`,
    sharedModsSourceDir: trimTrailingSlash(sharedModsSourceDir),
  };
}

export function serializeSessionManifest(manifest: CoOpSessionManifest): string {
  return JSON.stringify(manifest, null, 2);
}

export function prepareManifestFileLines(manifest: CoOpSessionManifest): string[] {
  return serializeSessionManifest(manifest).split("\n");
}
