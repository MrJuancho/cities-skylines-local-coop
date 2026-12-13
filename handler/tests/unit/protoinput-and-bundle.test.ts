import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";
import { describe, expect, it } from "vitest";
import { buildProtoInputProfile } from "../../src/core/protoinput-profile";

const bundlePath = resolve(__dirname, "../../dist/CitiesSkylines_LocalCoop.js");

describe("buildProtoInputProfile (dual KB+M default)", () => {
  it("enables Unity focus and fake cursor hooks while keeping XInput disabled by default", () => {
    const profile = buildProtoInputProfile({ controllerXInputEnabled: false });

    expect(profile).toEqual({
      supportsMultipleKeyboardsAndMice: true,
      injectRuntimeEasyHookMethod: true,
      focusHooks: true,
      getCursorPosHook: true,
      setCursorPosHook: true,
      drawFakeCursor: true,
      rawInputFilter: true,
      mouseActivateFilter: true,
      registerRawInputHook: true,
      xinputHook: false,
      hookXInputEnabled: false,
    });
  });
});

describe("ES5 Nucleus bundle execution smoke test", () => {
  it("emits valid ES5 bundle that configures Game metadata and executes Game.Play for P1 and P2", () => {
    expect(existsSync(bundlePath)).toBe(true);
    const source = readFileSync(bundlePath, "utf8");

    expect(source).not.toMatch(/\b(import|export)\s/);
    expect(source).not.toMatch(/=>/);
    expect(source).not.toMatch(/\b(const|let|class)\s/);

    const writtenFiles: Record<string, string[]> = {};
    const mirroredDirs: Array<{ from: string; to: string }> = [];
    const addedOptions: Array<{ name: string; key: string; values: string[] }> = [];

    const mockGame: Record<string, unknown> = {
      Hook: {},
      ProtoInput: {},
      AddOption(name: string, _desc: string, key: string, values: string[]) {
        addedOptions.push({ name, key, values });
      },
    };

    let currentContext: Record<string, unknown> = {};
    const sandbox = vm.createContext({
      Game: mockGame,
      Nucleus: { Folder: { InstancedGameFolder: 1 } },
      System: {
        IO: {
          Directory: {
            Exists: () => true,
            CreateDirectory: () => undefined,
          },
        },
      },
      get Context() {
        return currentContext;
      },
    });

    vm.runInContext(source, sandbox);

    expect(mockGame.ExecutableName).toBe("Cities.exe");
    expect(mockGame.SteamID).toBe("255710");
    expect(mockGame.MaxPlayers).toBe(2);
    expect(mockGame.MaxPlayersOneMonitor).toBe(2);
    expect(mockGame.UseNucleusEnvironment).toBe(true);
    expect(addedOptions.map((o) => o.key)).toEqual([
      "SteamWorkshop",
      "HudScalePreset",
      "MutePlayer2Audio",
      "ControllerSupport",
      "LocalPort",
    ]);

    const playFn = mockGame.Play as () => void;
    expect(typeof playFn).toBe("function");

    const runPlayForSlot = (playerId: number, nickname: string) => {
      currentContext = {
        PlayerID: playerId,
        Nickname: nickname,
        Width: 960,
        Height: 1080,
        MonitorWidth: 1920,
        MonitorHeight: 1080,
        NumberOfMonitors: 1,
        EnvironmentPlayer: `C:\\Users\\Test\\NucleusCoop\\Player${playerId + 1}`,
        RootInstallFolder: "C:\\Games\\Cities_Skylines",
        Options: {
          SteamWorkshop: "Disabled",
          HudScalePreset: "Auto",
          MutePlayer2Audio: "Enabled",
          ControllerSupport: "Disabled",
          LocalPort: "4230",
        },
        StartArguments: "",
        WriteTextFile(path: string, lines: string[]) {
          writtenFiles[path] = lines;
        },
        CopyFolder(from: string, to: string) {
          mirroredDirs.push({ from, to });
        },
      };
      playFn();
      return currentContext;
    };

    const p1Ctx = runPlayForSlot(0, "Player1");
    const p2Ctx = runPlayForSlot(1, "Player2");

    const p1ManifestPath =
      "C:\\Users\\Test\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json";
    const p2ManifestPath =
      "C:\\Users\\Test\\NucleusCoop\\Player2\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json";

    expect(writtenFiles[p1ManifestPath]).toBeDefined();
    expect(writtenFiles[p2ManifestPath]).toBeDefined();

    const p1Manifest = JSON.parse(writtenFiles[p1ManifestPath].join("\n"));
    const p2Manifest = JSON.parse(writtenFiles[p2ManifestPath].join("\n"));

    expect(p1Manifest.sessionId).toBe(p2Manifest.sessionId);
    expect(p1Manifest.player.role).toBe("host");
    expect(p2Manifest.player.role).toBe("client");
    expect(p1Manifest.audio.muteInstance).toBe(false);
    expect(p2Manifest.audio.muteInstance).toBe(true);
    expect(p1Ctx.StartArguments).toContain("--noWorkshop");
    expect(p2Ctx.StartArguments).toContain(`-coop-manifest "${p2ManifestPath}"`);
    expect(mirroredDirs.length).toBe(2);
  });
});
