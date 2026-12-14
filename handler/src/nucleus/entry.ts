import { buildLaunchArgs } from "../core/launch-args-builder";
import { formatStructuredLog } from "../core/logger";
import {
  buildInstanceManifest,
  createLaunchSessionTracker,
  prepareManifestFileLines,
  resolveInstancePaths,
} from "../core/manifest-builder";
import { parseHandlerOptions, parsePlayerSlot } from "../core/options-parser";
import { buildProtoInputProfile } from "../core/protoinput-profile";
import type { WindowBounds } from "../core/types";

const sessionTracker = createLaunchSessionTracker(function generateSessionId() {
  return "coop-" + String(new Date().getTime());
});

function applyProtoInputProfile(controllerXInputEnabled: boolean): void {
  const profile = buildProtoInputProfile({ controllerXInputEnabled });

  Game.SupportsMultipleKeyboardsAndMice = profile.supportsMultipleKeyboardsAndMice;
  Game.Hook.DInputEnabled = false;
  Game.Hook.XInputEnabled = profile.hookXInputEnabled;

  Game.ProtoInput.InjectRuntime_EasyHookMethod = profile.injectRuntimeEasyHookMethod;
  Game.ProtoInput.FocusHooks = profile.focusHooks;
  Game.ProtoInput.GetCursorPosHook = profile.getCursorPosHook;
  Game.ProtoInput.SetCursorPosHook = profile.setCursorPosHook;
  Game.ProtoInput.DrawFakeCursor = profile.drawFakeCursor;
  Game.ProtoInput.RawInputFilter = profile.rawInputFilter;
  Game.ProtoInput.MouseActivateFilter = profile.mouseActivateFilter;
  Game.ProtoInput.RegisterRawInputHook = profile.registerRawInputHook;
  Game.ProtoInput.XinputHook = profile.xinputHook;
}

function mirrorCuratedModsIfPresent(sourceDir: string, targetDir: string): void {
  if (typeof System !== "undefined" && System.IO && System.IO.Directory) {
    if (!System.IO.Directory.Exists(sourceDir)) {
      return;
    }
    if (!System.IO.Directory.Exists(targetDir)) {
      System.IO.Directory.CreateDirectory(targetDir);
    }
  }

  if (typeof Context.CopyFolder === "function") {
    Context.CopyFolder(sourceDir, targetDir);
  }
}

function ensureProfileDirectory(profileRoot: string): void {
  if (typeof System !== "undefined" && System.IO && System.IO.Directory) {
    if (!System.IO.Directory.Exists(profileRoot)) {
      System.IO.Directory.CreateDirectory(profileRoot);
    }
  }
}

function removeStaleFileIfExists(filePath: string): void {
  if (typeof System !== "undefined" && System.IO && System.IO.File) {
    if (System.IO.File.Exists(filePath)) {
      System.IO.File.Delete(filePath);
    }
  }
}

Game.GameName = "Cities: Skylines";
Game.GUID = "CitiesSkylines_LocalCoop";
Game.ExecutableName = "Cities.exe";
Game.SteamID = "255710";
Game.MaxPlayers = 2;
Game.MaxPlayersOneMonitor = 2;

Game.UseNucleusEnvironment = true;
Game.UseGoldberg = true;
Game.SupportsKeyboard = true;
Game.ResetWindows = true;
Game.UserProfileConfigPath = "AppData\\Local\\Colossal Order\\Cities_Skylines";
Game.UserProfileSavePath = "AppData\\Local\\Colossal Order\\Cities_Skylines\\Saves";

Game.Hook.ForceFocus = true;
Game.Hook.ForceFocusWindowName = "Cities: Skylines";

Game.AddOption(
  "Steam Workshop Mods",
  "Disabled (recommended) uses curated local mods only for lower RAM and Steam/Epic compatibility.",
  "SteamWorkshop",
  ["Disabled", "Enabled"]
);
Game.AddOption(
  "Split-Screen HUD Scale",
  "Auto adapts UI scale on single-monitor split-screen; Normal keeps 100%.",
  "HudScalePreset",
  ["Auto", "Compact", "Normal"]
);
Game.AddOption(
  "Mute Player 2 Audio",
  "Mutes Player 2 by default to avoid overlapping music and city echo.",
  "MutePlayer2Audio",
  ["Enabled", "Disabled"]
);
Game.AddOption(
  "Gamepad Support (XInput Mod)",
  "Routes XInput controllers per instance without Steam Input for use with a community controller mod.",
  "ControllerSupport",
  ["Disabled", "Enabled"]
);
Game.AddOption(
  "Local CSM Port",
  "Local UDP port used by CSM on 127.0.0.1.",
  "LocalPort",
  ["4230", "4231", "4232", "4235"]
);

applyProtoInputProfile(false);

Game.Play = function playInstance(): void {
  const slotResult = parsePlayerSlot(Context.PlayerID);
  if (!slotResult.ok) {
    throw new Error(slotResult.message);
  }

  const optionsResult = parseHandlerOptions(Context.Options);
  if (!optionsResult.ok) {
    throw new Error(optionsResult.message);
  }

  const slot = slotResult.value;
  const options = optionsResult.value;
  applyProtoInputProfile(options.controllerXInputEnabled);

  const sessionId = sessionTracker.resolveForSlot(slot);
  const sharedModsDir = Context.RootInstallFolder + "\\CoopMods";
  const paths = resolveInstancePaths(Context.EnvironmentPlayer, sharedModsDir);

  ensureProfileDirectory(paths.profileRoot);
  mirrorCuratedModsIfPresent(paths.sharedModsSourceDir, paths.targetModsDir);

  const bounds: WindowBounds = {
    width: Context.Width,
    height: Context.Height,
    monitorWidth: Context.MonitorWidth || Context.Width,
    monitorHeight: Context.MonitorHeight || Context.Height,
    isDualMonitor: (Context.NumberOfMonitors || 1) > 1,
  };

  const manifestResult = buildInstanceManifest({
    slot,
    sessionId,
    bounds,
    options,
    ...(Context.Nickname !== undefined ? { nickname: Context.Nickname } : {}),
  });

  if (!manifestResult.ok) {
    throw new Error(manifestResult.message);
  }

  removeStaleFileIfExists(paths.manifestPath);
  Context.WriteTextFile(paths.manifestPath, prepareManifestFileLines(manifestResult.value));

  Context.StartArguments = buildLaunchArgs({
    windowWidth: manifestResult.value.display.windowWidth,
    windowHeight: manifestResult.value.display.windowHeight,
    manifestPath: paths.manifestPath,
    steamWorkshopEnabled: options.steamWorkshopEnabled,
  });

  const logLine = formatStructuredLog({
    timestamp: new Date().toISOString(),
    component: "NucleusHandler",
    instance: slot === 0 ? "P1" : "P2",
    role: manifestResult.value.player.role,
    session: sessionId,
    port: options.localPort,
    state: "Initializing",
    event: "ManifestWritten",
    detail: "Prepared instance launch args and coop-session.json",
  });
  Context.WriteTextFile(paths.logPath, [logLine]);
};
