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
  type HudScalePreset,
  type InputProfileConfig,
  type LayoutMode,
  type LocalNetworkEndpoint,
  type ManifestValidationErrorCode,
  type ModProfileConfig,
  type PlayerInstanceProfile,
  type ValidationResult,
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

function fail<T>(
  errorCode: ManifestValidationErrorCode,
  message: string
): ValidationResult<T> {
  return { ok: false, errorCode, message };
}

function isPlainObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isInteger(value: unknown): value is number {
  return typeof value === "number" && Number.isInteger(value);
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

  const name = raw.name;
  if (
    typeof name !== "string" ||
    name.length < 1 ||
    name.length > MAX_PLAYER_NAME_LENGTH ||
    name.trim() !== name
  ) {
    return fail(
      "ManifestInvalid",
      "player.name must be a trimmed non-empty string of 1..32 characters."
    );
  }

  return { ok: true, value: { slot, role: expectedRole, name } };
}

function parseNetwork(raw: unknown): ValidationResult<LocalNetworkEndpoint> {
  if (!isPlainObject(raw)) {
    return fail("ManifestInvalid", "Missing or invalid 'network' section.");
  }

  if (raw.hostAddress !== LOOPBACK_HOST) {
    return fail(
      "ManifestInvalid",
      `network.hostAddress must be '${LOOPBACK_HOST}'.`
    );
  }

  if (!isInteger(raw.port) || raw.port < MIN_PORT || raw.port > MAX_PORT) {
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

  const layoutMode = raw.layoutMode;
  if (
    typeof layoutMode !== "string" ||
    !VALID_LAYOUT_MODES.includes(layoutMode as LayoutMode)
  ) {
    return fail("ManifestInvalid", "display.layoutMode is invalid.");
  }

  if (!isInteger(raw.windowWidth) || raw.windowWidth < MIN_WINDOW_WIDTH) {
    return fail(
      "ManifestInvalid",
      `display.windowWidth must be an integer >= ${MIN_WINDOW_WIDTH}.`
    );
  }

  if (!isInteger(raw.windowHeight) || raw.windowHeight < MIN_WINDOW_HEIGHT) {
    return fail(
      "ManifestInvalid",
      `display.windowHeight must be an integer >= ${MIN_WINDOW_HEIGHT}.`
    );
  }

  const hudScalePreset = raw.hudScalePreset;
  if (
    typeof hudScalePreset !== "string" ||
    !VALID_HUD_PRESETS.includes(hudScalePreset as HudScalePreset)
  ) {
    return fail("ManifestInvalid", "display.hudScalePreset is invalid.");
  }

  return {
    ok: true,
    value: {
      layoutMode: layoutMode as LayoutMode,
      windowWidth: raw.windowWidth,
      windowHeight: raw.windowHeight,
      hudScalePreset: hudScalePreset as HudScalePreset,
    },
  };
}

function parseBooleanSection<K extends string>(
  raw: unknown,
  sectionName: string,
  fieldName: K
): ValidationResult<Record<K, boolean>> {
  if (!isPlainObject(raw) || typeof raw[fieldName] !== "boolean") {
    return fail(
      "ManifestInvalid",
      `${sectionName}.${fieldName} must be a boolean.`
    );
  }
  return {
    ok: true,
    value: { [fieldName]: raw[fieldName] } as Record<K, boolean>,
  };
}

export function validateSessionManifest(
  raw: unknown
): ValidationResult<CoOpSessionManifest> {
  if (!isPlainObject(raw)) {
    return fail("ManifestInvalid", "Manifest root must be a JSON object.");
  }

  if (raw.schemaVersion !== MANIFEST_SCHEMA_VERSION) {
    return fail(
      "SchemaVersionUnsupported",
      `Unsupported schemaVersion '${String(raw.schemaVersion)}'; expected '${MANIFEST_SCHEMA_VERSION}'.`
    );
  }

  if (typeof raw.sessionId !== "string" || !SESSION_ID_PATTERN.test(raw.sessionId)) {
    return fail(
      "ManifestInvalid",
      "sessionId must match ^[a-zA-Z0-9_-]{4,64}$."
    );
  }

  const player = parsePlayer(raw.player);
  if (!player.ok) return player;

  const network = parseNetwork(raw.network);
  if (!network.ok) return network;

  const display = parseDisplay(raw.display);
  if (!display.ok) return display;

  const audio = parseBooleanSection(raw.audio, "audio", "muteInstance");
  if (!audio.ok) return audio;

  const mods = parseBooleanSection(raw.mods, "mods", "steamWorkshopEnabled");
  if (!mods.ok) return mods;

  const input = parseBooleanSection(
    raw.input,
    "input",
    "controllerXInputEnabled"
  );
  if (!input.ok) return input;

  return {
    ok: true,
    value: {
      schemaVersion: MANIFEST_SCHEMA_VERSION,
      sessionId: raw.sessionId,
      player: player.value,
      network: network.value,
      display: display.value,
      audio: audio.value as AudioConfig,
      mods: mods.value as ModProfileConfig,
      input: input.value as InputProfileConfig,
    },
  };
}

export function serializeSessionManifest(manifest: CoOpSessionManifest): string {
  return JSON.stringify(manifest, null, 2);
}
