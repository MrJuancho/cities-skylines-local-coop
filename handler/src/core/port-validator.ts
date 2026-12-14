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

function parsePortString(raw: string): ValidationResult<number, "InvalidPort"> {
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
  return { ok: true, value: parseInt(trimmed, 10) };
}

function parseRawPortNumber(
  raw: unknown
): ValidationResult<number, "InvalidPort"> {
  if (raw === undefined || raw === null) {
    return { ok: true, value: DEFAULT_CSM_PORT };
  }
  if (typeof raw === "number") {
    return { ok: true, value: raw };
  }
  if (typeof raw === "string") {
    return parsePortString(raw);
  }
  return {
    ok: false,
    errorCode: "InvalidPort",
    message: "Port must be a number or numeric string.",
  };
}

export function validatePort(
  raw: unknown
): ValidationResult<number, "InvalidPort"> {
  const parsedResult = parseRawPortNumber(raw);
  if (!parsedResult.ok) {
    return parsedResult;
  }

  const parsed = parsedResult.value;
  if (!isWholeNumber(parsed) || parsed < MIN_PORT || parsed > MAX_PORT) {
    return {
      ok: false,
      errorCode: "InvalidPort",
      message: `Port must be an integer between ${MIN_PORT} and ${MAX_PORT}.`,
    };
  }

  return { ok: true, value: parsed };
}
