import {
  DEFAULT_CSM_PORT,
  MAX_PORT,
  MIN_PORT,
  type ValidationResult,
} from "./types";

const DIGITS_ONLY = /^\d+$/;

function isWholeNumber(value: number): boolean {
  return isFinite(value) && Math.floor(value) === value;
}

export function validatePort(
  raw: unknown
): ValidationResult<number, "InvalidPort"> {
  if (raw === undefined || raw === null) {
    return { ok: true, value: DEFAULT_CSM_PORT };
  }

  let parsed: number;
  if (typeof raw === "number") {
    parsed = raw;
  } else if (typeof raw === "string") {
    const trimmed = raw.trim();
    if (trimmed.length === 0) {
      return { ok: true, value: DEFAULT_CSM_PORT };
    }
    if (!DIGITS_ONLY.test(trimmed)) {
      return {
        ok: false,
        errorCode: "InvalidPort",
        message: `Port '${raw}' must contain digits only.`,
      };
    }
    parsed = parseInt(trimmed, 10);
  } else {
    return {
      ok: false,
      errorCode: "InvalidPort",
      message: "Port must be a number or numeric string.",
    };
  }

  if (!isWholeNumber(parsed) || parsed < MIN_PORT || parsed > MAX_PORT) {
    return {
      ok: false,
      errorCode: "InvalidPort",
      message: `Port must be an integer between ${MIN_PORT} and ${MAX_PORT}.`,
    };
  }

  return { ok: true, value: parsed };
}
