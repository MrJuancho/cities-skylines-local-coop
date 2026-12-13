import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import Ajv2020 from "ajv/dist/2020.js";
import { describe, expect, it } from "vitest";
import {
  serializeSessionManifest,
  validateSessionManifest,
} from "../../src/core/manifest-builder";
import type { CoOpSessionManifest } from "../../src/core/types";

const repoRoot = resolve(__dirname, "../../..");
const schemaPath = resolve(
  repoRoot,
  "specs/001-two-player-local-coop/contracts/session-manifest.schema.json"
);
const fixturesDir = resolve(repoRoot, "contracts/fixtures");

function loadJson(filePath: string): unknown {
  return JSON.parse(readFileSync(filePath, "utf8"));
}

const ajv = new Ajv2020({ strict: true, allErrors: true });
const validateSchema = ajv.compile(loadJson(schemaPath) as object);

describe("SessionManifest JSON Schema & Golden Fixtures", () => {
  it("accepts valid host and client golden fixtures against schema and boundary validator", () => {
    const hostRaw = loadJson(resolve(fixturesDir, "valid-host-splitscreen.json"));
    const clientRaw = loadJson(resolve(fixturesDir, "valid-client-splitscreen.json"));

    expect(validateSchema(hostRaw)).toBe(true);
    expect(validateSchema(clientRaw)).toBe(true);

    const hostResult = validateSessionManifest(hostRaw);
    const clientResult = validateSessionManifest(clientRaw);

    expect(hostResult.ok).toBe(true);
    expect(clientResult.ok).toBe(true);

    if (hostResult.ok && clientResult.ok) {
      expect(hostResult.value.player.slot).toBe(0);
      expect(hostResult.value.player.role).toBe("host");
      expect(clientResult.value.player.slot).toBe(1);
      expect(clientResult.value.player.role).toBe("client");
      expect(hostResult.value.sessionId).toBe(clientResult.value.sessionId);

      const serialized = serializeSessionManifest(hostResult.value);
      expect(validateSchema(JSON.parse(serialized))).toBe(true);
    }
  });

  it("rejects invalid-version golden fixture in both schema and validator", () => {
    const invalidVersion = loadJson(resolve(fixturesDir, "invalid-version.json"));

    expect(validateSchema(invalidVersion)).toBe(false);

    const result = validateSessionManifest(invalidVersion);
    expect(result.ok).toBe(false);
    if (!result.ok) {
      expect(result.errorCode).toBe("SchemaVersionUnsupported");
    }
  });

  it.each([
    ["sessionId too short", (m: Record<string, unknown>) => ({ ...m, sessionId: "abc" })],
    ["sessionId illegal char", (m: Record<string, unknown>) => ({ ...m, sessionId: "bad id!" })],
    [
      "player slot exceeds 2-player cap",
      (m: Record<string, unknown>) => ({
        ...m,
        player: { slot: 2, role: "client", name: "Player3" },
      }),
    ],
    [
      "mismatched slot 0 with client role",
      (m: Record<string, unknown>) => ({
        ...m,
        player: { slot: 0, role: "client", name: "Player1" },
      }),
    ],
    [
      "mismatched slot 1 with host role",
      (m: Record<string, unknown>) => ({
        ...m,
        player: { slot: 1, role: "host", name: "Player2" },
      }),
    ],
    [
      "blank player name",
      (m: Record<string, unknown>) => ({
        ...m,
        player: { slot: 0, role: "host", name: "   " },
      }),
    ],
    [
      "untrimmed player name",
      (m: Record<string, unknown>) => ({
        ...m,
        player: { slot: 0, role: "host", name: " Player1 " },
      }),
    ],
    [
      "player name exceeding 32 chars",
      (m: Record<string, unknown>) => ({
        ...m,
        player: { slot: 0, role: "host", name: "A".repeat(33) },
      }),
    ],
    [
      "non-loopback hostAddress",
      (m: Record<string, unknown>) => ({
        ...m,
        network: { hostAddress: "192.168.1.10", port: 4230 },
      }),
    ],
    [
      "port below 1024",
      (m: Record<string, unknown>) => ({
        ...m,
        network: { hostAddress: "127.0.0.1", port: 80 },
      }),
    ],
    [
      "port above 65535",
      (m: Record<string, unknown>) => ({
        ...m,
        network: { hostAddress: "127.0.0.1", port: 70000 },
      }),
    ],
    [
      "windowWidth below 640",
      (m: Record<string, unknown>) => ({
        ...m,
        display: {
          layoutMode: "split_vertical",
          windowWidth: 639,
          windowHeight: 1080,
          hudScalePreset: "auto",
        },
      }),
    ],
    [
      "windowHeight below 480",
      (m: Record<string, unknown>) => ({
        ...m,
        display: {
          layoutMode: "split_horizontal",
          windowWidth: 1920,
          windowHeight: 479,
          hudScalePreset: "auto",
        },
      }),
    ],
    [
      "invalid layoutMode",
      (m: Record<string, unknown>) => ({
        ...m,
        display: {
          layoutMode: "quad_screen",
          windowWidth: 960,
          windowHeight: 1080,
          hudScalePreset: "auto",
        },
      }),
    ],
    [
      "invalid hudScalePreset",
      (m: Record<string, unknown>) => ({
        ...m,
        display: {
          layoutMode: "split_vertical",
          windowWidth: 960,
          windowHeight: 1080,
          hudScalePreset: "huge",
        },
      }),
    ],
    ["missing player section", (m: Record<string, unknown>) => ({ ...m, player: null })],
    ["missing network section", (m: Record<string, unknown>) => ({ ...m, network: null })],
    ["missing display section", (m: Record<string, unknown>) => ({ ...m, display: null })],
    ["non-boolean audio.muteInstance", (m: Record<string, unknown>) => ({ ...m, audio: { muteInstance: "yes" } })],
    ["non-boolean mods.steamWorkshopEnabled", (m: Record<string, unknown>) => ({ ...m, mods: { steamWorkshopEnabled: 1 } })],
    ["non-boolean input.controllerXInputEnabled", (m: Record<string, unknown>) => ({ ...m, input: null })],
  ])("rejects invalid manifest: %s", (_label, mutate) => {
    const base = loadJson(
      resolve(fixturesDir, "valid-host-splitscreen.json")
    ) as CoOpSessionManifest;
    const mutated = mutate(base as unknown as Record<string, unknown>);

    expect(validateSchema(mutated)).toBe(false);
    const result = validateSessionManifest(mutated);
    expect(result.ok).toBe(false);
    if (!result.ok) {
      expect(result.errorCode).toBe("ManifestInvalid");
      expect(result.message.length).toBeGreaterThan(0);
    }
  });

  it("rejects non-object manifest root", () => {
    const result = validateSessionManifest(["not", "an", "object"]);
    expect(result.ok).toBe(false);
    if (!result.ok) {
      expect(result.errorCode).toBe("ManifestInvalid");
    }
  });
});
