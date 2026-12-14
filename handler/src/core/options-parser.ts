import { validatePort } from "./port-validator";
import type {
  HandlerOptions,
  HudScalePreset,
  PlayerSlot,
  ValidationResult,
} from "./types";

export interface RawNucleusOptions {
  readonly SteamWorkshop?: string;
  readonly HudScalePreset?: string;
  readonly MutePlayer2Audio?: string;
  readonly ControllerSupport?: string;
  readonly LocalPort?: string | number;
}

function parseToggle(
  raw: string | undefined,
  defaultValue: boolean
): ValidationResult<boolean, "InvalidOption"> {
  if (raw === undefined || raw.trim().length === 0) {
    return { ok: true, value: defaultValue };
  }
  const normalized = raw.trim().toLowerCase();
  if (normalized === "enabled") return { ok: true, value: true };
  if (normalized === "disabled") return { ok: true, value: false };
  return {
    ok: false,
    errorCode: "InvalidOption",
    message: `Expected 'Enabled' or 'Disabled', got '${raw}'.`,
  };
}

function parseHudPreset(
  raw: string | undefined
): ValidationResult<HudScalePreset, "InvalidOption"> {
  if (raw === undefined || raw.trim().length === 0) {
    return { ok: true, value: "auto" };
  }
  const normalized = raw.trim().toLowerCase();
  if (normalized === "auto" || normalized === "compact" || normalized === "normal") {
    return { ok: true, value: normalized };
  }
  return {
    ok: false,
    errorCode: "InvalidOption",
    message: `Unsupported HudScalePreset '${raw}'.`,
  };
}

export function parsePlayerSlot(
  raw: unknown
): ValidationResult<PlayerSlot, "InvalidSlot"> {
  if (raw === 0 || raw === 1) {
    return { ok: true, value: raw };
  }
  return {
    ok: false,
    errorCode: "InvalidSlot",
    message: `Player slot '${String(raw)}' exceeds the 2-player cap (allowed: 0 or 1).`,
  };
}

export function parseHandlerOptions(
  raw: RawNucleusOptions | undefined
): ValidationResult<HandlerOptions, "InvalidOption" | "InvalidPort"> {
  const input = raw ?? {};

  const workshop = parseToggle(input.SteamWorkshop, false);
  if (!workshop.ok) return workshop;

  const hudPreset = parseHudPreset(input.HudScalePreset);
  if (!hudPreset.ok) return hudPreset;

  const muteP2 = parseToggle(input.MutePlayer2Audio, true);
  if (!muteP2.ok) return muteP2;

  const controllerXInput = parseToggle(input.ControllerSupport, false);
  if (!controllerXInput.ok) return controllerXInput;

  const port = validatePort(input.LocalPort);
  if (!port.ok) return port;

  return {
    ok: true,
    value: {
      steamWorkshopEnabled: workshop.value,
      hudScalePreset: hudPreset.value,
      mutePlayer2Audio: muteP2.value,
      controllerXInputEnabled: controllerXInput.value,
      localPort: port.value,
    },
  };
}
