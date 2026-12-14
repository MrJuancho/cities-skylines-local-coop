import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";
import { describe, expect, it } from "vitest";
import {
  createLaunchSessionTracker,
  prepareManifestFileLines,
} from "../../src/core/manifest-builder";
import type { CoOpSessionManifest } from "../../src/core/types";

const bundlePath = resolve(__dirname, "../../dist/CitiesSkylines_LocalCoop.js");

describe("US4: Idempotent session launch & crash recovery", () => {
  it("regenerates a clean sessionId after a partial crash on slot 0 and shares it across P1/P2", () => {
    let seq = 0;
    const tracker = createLaunchSessionTracker(() => `coop-run-${++seq}`);

    const crashedRunP1 = tracker.resolveForSlot(0);
    expect(crashedRunP1).toBe("coop-run-1");

    // Simulated crash before slot 1; next session starts fresh at slot 0.
    const freshRunP1 = tracker.resolveForSlot(0);
    const freshRunP2 = tracker.resolveForSlot(1);

    expect(freshRunP1).toBe("coop-run-2");
    expect(freshRunP2).toBe("coop-run-2");
    expect(freshRunP1).not.toBe(crashedRunP1);
  });

  it("serializes deterministic manifest lines that cleanly overwrite any stale manifest", () => {
    const manifest: CoOpSessionManifest = {
      schemaVersion: "1.0.0",
      sessionId: "coop-run-2",
      player: { slot: 0, role: "host", name: "Player1" },
      network: { hostAddress: "127.0.0.1", port: 4230 },
      display: {
        layoutMode: "split_vertical",
        windowWidth: 960,
        windowHeight: 1080,
        hudScalePreset: "auto",
      },
      audio: { muteInstance: false },
      mods: { steamWorkshopEnabled: false },
      input: { controllerXInputEnabled: false },
    };

    const lines = prepareManifestFileLines(manifest);
    expect(lines.length).toBeGreaterThan(5);
    expect(JSON.parse(lines.join("\n"))).toEqual(manifest);
  });

  it("overwrites stale coop-session.json atomically on repeated ES5 bundle launches", () => {
    const source = readFileSync(bundlePath, "utf8");
    const deletedFiles: string[] = [];
    const writtenFiles: Record<string, string[]> = {};

    const p1ManifestPath =
      "C:\\Users\\Test\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json";
    writtenFiles[p1ManifestPath] = ['{ "stale": true }'];

    const mockGame: Record<string, unknown> = {
      Hook: {},
      ProtoInput: {},
      AddOption: () => undefined,
    };

    let currentContext: Record<string, unknown> = {};
    const sandbox = vm.createContext({
      Game: mockGame,
      System: {
        IO: {
          Directory: {
            Exists: () => true,
            CreateDirectory: () => undefined,
          },
          File: {
            Exists: (p: string) => Boolean(writtenFiles[p]),
            Delete: (p: string) => {
              deletedFiles.push(p);
              delete writtenFiles[p];
            },
          },
        },
      },
      get Context() {
        return currentContext;
      },
    });

    vm.runInContext(source, sandbox);
    const play = mockGame.Play as () => void;

    const launchSlot = (slot: number) => {
      currentContext = {
        PlayerID: slot,
        Nickname: slot === 0 ? "Player1" : "Player2",
        Width: 960,
        Height: 1080,
        MonitorWidth: 1920,
        MonitorHeight: 1080,
        NumberOfMonitors: 1,
        EnvironmentPlayer: `C:\\Users\\Test\\NucleusCoop\\Player${slot + 1}`,
        RootInstallFolder: "C:\\Games\\Cities_Skylines",
        Options: {},
        StartArguments: "",
        WriteTextFile(path: string, lines: string[]) {
          writtenFiles[path] = lines;
        },
        CopyFolder: () => undefined,
      };
      play();
    };

    launchSlot(0);
    launchSlot(1);

    expect(deletedFiles).toContain(p1ManifestPath);
    const parsedP1 = JSON.parse(writtenFiles[p1ManifestPath].join("\n"));
    expect(parsedP1.schemaVersion).toBe("1.0.0");
    expect(parsedP1.stale).toBeUndefined();
  });
});
