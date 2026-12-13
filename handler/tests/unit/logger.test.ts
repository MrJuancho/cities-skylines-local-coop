import { describe, expect, it } from "vitest";
import { formatStructuredLog } from "../../src/core/logger";

describe("formatStructuredLog", () => {
  it("formats a canonical single-line structured log entry", () => {
    const line = formatStructuredLog({
      timestamp: "2026-12-13T10:15:02Z",
      component: "NucleusHandler",
      instance: "P1",
      role: "host",
      session: "coop-20261213-001",
      port: 4230,
      state: "Initializing",
      event: "ManifestWritten",
      detail: "Wrote coop-session.json",
    });

    expect(line).toBe(
      '[2026-12-13T10:15:02Z] [NucleusHandler] instance=P1 role=host session=coop-20261213-001 port=4230 state=Initializing event=ManifestWritten detail="Wrote coop-session.json"'
    );
  });

  it("includes errorCode when provided and escapes quotes in detail", () => {
    const line = formatStructuredLog({
      timestamp: "2026-12-13T10:16:00Z",
      component: "NucleusHandler",
      instance: "P2",
      role: "client",
      session: "coop-20261213-001",
      port: 4230,
      state: "Error",
      event: "ValidationFailed",
      errorCode: "ManifestInvalid",
      detail: 'Invalid value "bad"',
    });

    expect(line).toBe(
      '[2026-12-13T10:16:00Z] [NucleusHandler] instance=P2 role=client session=coop-20261213-001 port=4230 state=Error event=ValidationFailed errorCode=ManifestInvalid detail="Invalid value \\"bad\\""'
    );
  });
});
