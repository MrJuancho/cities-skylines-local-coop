export const MANIFEST_SCHEMA_VERSION = "1.0.0" as const;
export const LOOPBACK_HOST = "127.0.0.1" as const;
export const DEFAULT_CSM_PORT = 4230;
export const MIN_PORT = 1024;
export const MAX_PORT = 65535;
export const MIN_WINDOW_WIDTH = 640;
export const MIN_WINDOW_HEIGHT = 480;
export const MAX_PLAYER_NAME_LENGTH = 32;
export const SESSION_ID_PATTERN = /^[a-zA-Z0-9_-]{4,64}$/;

export type PlayerSlot = 0 | 1;
export type PlayerRole = "host" | "client";
export type LayoutMode = "split_horizontal" | "split_vertical" | "dual_monitor";
export type HudScalePreset = "auto" | "compact" | "normal";

export type ManifestValidationErrorCode =
  | "SchemaVersionUnsupported"
  | "ManifestInvalid";

export interface PlayerInstanceProfile {
  readonly slot: PlayerSlot;
  readonly role: PlayerRole;
  readonly name: string;
}

export interface LocalNetworkEndpoint {
  readonly hostAddress: typeof LOOPBACK_HOST;
  readonly port: number;
}

export interface DisplayLayoutConfig {
  readonly layoutMode: LayoutMode;
  readonly windowWidth: number;
  readonly windowHeight: number;
  readonly hudScalePreset: HudScalePreset;
}

export interface AudioConfig {
  readonly muteInstance: boolean;
}

export interface ModProfileConfig {
  readonly steamWorkshopEnabled: boolean;
}

export interface InputProfileConfig {
  readonly controllerXInputEnabled: boolean;
}

export interface CoOpSessionManifest {
  readonly schemaVersion: typeof MANIFEST_SCHEMA_VERSION;
  readonly sessionId: string;
  readonly player: PlayerInstanceProfile;
  readonly network: LocalNetworkEndpoint;
  readonly display: DisplayLayoutConfig;
  readonly audio: AudioConfig;
  readonly mods: ModProfileConfig;
  readonly input: InputProfileConfig;
}

export interface WindowBounds {
  readonly width: number;
  readonly height: number;
  readonly monitorWidth: number;
  readonly monitorHeight: number;
  readonly isDualMonitor: boolean;
}

export interface HandlerOptions {
  readonly steamWorkshopEnabled: boolean;
  readonly hudScalePreset: HudScalePreset;
  readonly mutePlayer2Audio: boolean;
  readonly controllerXInputEnabled: boolean;
  readonly localPort: number;
}

export type ValidationResult<T, E extends string = ManifestValidationErrorCode> =
  | { readonly ok: true; readonly value: T }
  | { readonly ok: false; readonly errorCode: E; readonly message: string };
