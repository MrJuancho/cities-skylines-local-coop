import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import Ajv2020 from "ajv/dist/2020.js";
import { describe, expect, it } from "vitest";
import {
  buildInstanceManifest,
  createLaunchSessionTracker,
  inferLayoutMode,
  resolveInstancePaths,
} from "../../src/core/manifest-builder";
import type { HandlerOptions, WindowBounds } from "../../src/core/types";

const schemaPath = resolve(
  __dirname,
  "../../../specs/001-two-player-local-coop/contracts/session-manifest.schema.json"
);
const ajv = new Ajv2020({ strict: true, allErrors: true });
const validateSchema = ajv.compile(
  JSON.parse(readFileSync(schemaPath, "utf8")) as object
);

const defaultOptions: HandlerOptions = {
  steamWorkshopEnabled: false,
  hudScalePreset: "auto",
  mutePlayer2Audio: true,
  controllerXInputEnabled: false,
  localPort: 4230,
};

describe("inferLayoutMode", () => {
  it("detects dual_monitor, split_vertical, and split_horizontal accurately", () => {
    const dual: WindowBounds = {
      width: 1920,
      height: 1080,
      monitorWidth: 1920,
      monitorHeight: 1080,
      isDualMonitor: true,
    };
    const vertical: WindowBounds = {
      width: 960,
      height: 1080,
      monitorWidth: 1920,
      monitorHeight: 1080,
      isDualMonitor: false,
    };
    const horizontal: WindowBounds = {
      width: 1920,
      height: 540,
      monitorWidth: 1920,
      monitorHeight: 1080,
      isDualMonitor: false,
    };

    expect(inferLayoutMode(dual)).toBe("dual_monitor");
    expect(inferLayoutMode(vertical)).toBe("split_vertical");
    expect(inferLayoutMode(horizontal)).toBe("split_horizontal");
  });
});

describe("createLaunchSessionTracker & buildInstanceManifest", () => {
  it("creates one shared sessionId on slot 0 and reuses it identically for slot 1", () => {
    let counter = 1;
    const tracker = createLaunchSessionTracker(() => `coop-launch-${counter++}`);

    const sessionP1 = tracker.resolveForSlot(0);
    const sessionP2 = tracker.resolveForSlot(1);

    expect(sessionP1).toBe("coop-launch-1");
    expect(sessionP2).toBe("coop-launch-1");

    const nextLaunchP1 = tracker.resolveForSlot(0);
    expect(nextLaunchP1).toBe("coop-launch-2");
  });

  it("generates schema-valid Host (slot 0) and Client (slot 1) manifests with distinct names and P2 mute default", () => {
    const bounds: WindowBounds = {
      width: 960,
      height: 1080,
      monitorWidth: 1920,
      monitorHeight: 1080,
      isDualMonitor: false,
    };

    const p1 = buildInstanceManifest({
      slot: 0,
      sessionId: "coop-20261213-001",
      bounds,
      options: defaultOptions,
      nickname: "  Alice  ",
    });

    const p2 = buildInstanceManifest({
      slot: 1,
      sessionId: "coop-20261213-001",
      bounds,
      options: defaultOptions,
      nickname: "Alice",
    });

    expect(p1.ok).toBe(true);
    expect(p2.ok).toBe(true);

    if (p1.ok && p2.ok) {
      expect(validateSchema(p1.value)).toBe(true);
      expect(validateSchema(p2.value)).toBe(true);

      expect(p1.value.player.role).toBe("host");
      expect(p2.value.player.role).toBe("client");
      expect(p1.value.player.name).toBe("Alice");
      expect(p2.value.player.name).not.toBe(p1.value.player.name);
      expect(p1.value.audio.muteInstance).toBe(false);
      expect(p2.value.audio.muteInstance).toBe(true);
    }
  });

  it("uses fallback names Player1 / Player2 when nicknames are empty", () => {
    const bounds: WindowBounds = {
      width: 1920,
      height: 540,
      monitorWidth: 1920,
      monitorHeight: 1080,
      isDualMonitor: false,
    };

    const p1 = buildInstanceManifest({
      slot: 0,
      sessionId: "coop-20261213-002",
      bounds,
      options: defaultOptions,
      nickname: "   ",
    });
    const p2 = buildInstanceManifest({
      slot: 1,
      sessionId: "coop-20261213-002",
      bounds,
      options: { ...defaultOptions, mutePlayer2Audio: false },
    });

    expect(p1.ok).toBe(true);
    expect(p2.ok).toBe(true);
    if (p1.ok && p2.ok) {
      expect(p1.value.player.name).toBe("Player1");
      expect(p2.value.player.name).toBe("Player2");
      expect(p2.value.audio.muteInstance).toBe(false);
    }
  });
});

describe("resolveInstancePaths", () => {
  it("resolves isolated manifest, log, saves, and curated Addons\\Mods mirror paths deterministically", () => {
    const paths = resolveInstancePaths(
      "C:\\Users\\Juan\\NucleusCoop\\Player1",
      "C:\\Games\\Cities_Skylines\\CoopMods"
    );

    expect(paths.profileRoot).toBe(
      "C:\\Users\\Juan\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines"
    );
    expect(paths.manifestPath).toBe(
      "C:\\Users\\Juan\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json"
    );
    expect(paths.logPath).toBe(
      "C:\\Users\\Juan\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-handler.log"
    );
    expect(paths.targetModsDir).toBe(
      "C:\\Users\\Juan\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\Addons\\Mods"
    );
    expect(paths.sharedModsSourceDir).toBe("C:\\Games\\Cities_Skylines\\CoopMods");
  });
});
