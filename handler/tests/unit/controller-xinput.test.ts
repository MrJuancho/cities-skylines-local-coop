import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";
import { describe, expect, it } from "vitest";
import { parseHandlerOptions } from "../../src/core/options-parser";
import { buildProtoInputProfile } from "../../src/core/protoinput-profile";

const bundlePath = resolve(__dirname, "../../dist/CitiesSkylines_LocalCoop.js");

describe("US3: Optional XInput controller routing without Steam Input", () => {
  it("parses ControllerSupport option and rejects invalid toggle strings", () => {
    const enabled = parseHandlerOptions({ ControllerSupport: "Enabled" });
    expect(enabled.ok).toBe(true);
    if (enabled.ok) {
      expect(enabled.value.controllerXInputEnabled).toBe(true);
    }

    const disabled = parseHandlerOptions({ ControllerSupport: "Disabled" });
    expect(disabled.ok).toBe(true);
    if (disabled.ok) {
      expect(disabled.value.controllerXInputEnabled).toBe(false);
    }

    const invalid = parseHandlerOptions({ ControllerSupport: "SteamInput" });
    expect(invalid.ok).toBe(false);
  });

  it("enables XInput hooks while keeping DrawFakeCursor active for hybrid KB+M + gamepad play", () => {
    const profile = buildProtoInputProfile({ controllerXInputEnabled: true });

    expect(profile.xinputHook).toBe(true);
    expect(profile.hookXInputEnabled).toBe(true);
    expect(profile.drawFakeCursor).toBe(true);
    expect(profile.supportsMultipleKeyboardsAndMice).toBe(true);
  });

  it("applies conditional XInput hooks in ES5 bundle when ControllerSupport is Enabled", () => {
    const source = readFileSync(bundlePath, "utf8");
    const writtenFiles: Record<string, string[]> = {};

    const mockGame: Record<string, unknown> = {
      Hook: {} as Record<string, unknown>,
      ProtoInput: {} as Record<string, unknown>,
      AddOption: () => undefined,
    };

    const currentContext = {
      PlayerID: 1,
      Nickname: "CouchPlayer",
      Width: 960,
      Height: 1080,
      MonitorWidth: 1920,
      MonitorHeight: 1080,
      NumberOfMonitors: 1,
      EnvironmentPlayer: "C:\\Users\\Test\\NucleusCoop\\Player2",
      RootInstallFolder: "C:\\Games\\Cities_Skylines",
      Options: {
        SteamWorkshop: "Disabled",
        HudScalePreset: "Auto",
        MutePlayer2Audio: "Enabled",
        ControllerSupport: "Enabled",
        LocalPort: "4230",
      },
      StartArguments: "",
      WriteTextFile(path: string, lines: string[]) {
        writtenFiles[path] = lines;
      },
      CopyFolder: () => undefined,
    };

    const sandbox = vm.createContext({
      Game: mockGame,
      Context: currentContext,
      System: undefined,
    });

    vm.runInContext(source, sandbox);
    (mockGame.Play as () => void)();

    expect((mockGame.ProtoInput as Record<string, unknown>).XinputHook).toBe(true);
    expect((mockGame.Hook as Record<string, unknown>).XInputEnabled).toBe(true);
    expect((mockGame.ProtoInput as Record<string, unknown>).DrawFakeCursor).toBe(true);

    const manifestPath =
      "C:\\Users\\Test\\NucleusCoop\\Player2\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json";
    const manifest = JSON.parse(writtenFiles[manifestPath].join("\n"));
    expect(manifest.input.controllerXInputEnabled).toBe(true);
  });
});
