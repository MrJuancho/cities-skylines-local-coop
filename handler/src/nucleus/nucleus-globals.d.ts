interface NucleusHookConfig {
  ForceFocus: boolean;
  ForceFocusWindowName: string;
  DInputEnabled: boolean;
  XInputEnabled: boolean;
}

interface NucleusProtoInputConfig {
  InjectRuntime_EasyHookMethod: boolean;
  FocusHooks: boolean;
  GetCursorPosHook: boolean;
  SetCursorPosHook: boolean;
  DrawFakeCursor: boolean;
  RawInputFilter: boolean;
  MouseActivateFilter: boolean;
  RegisterRawInputHook: boolean;
  XinputHook: boolean;
}

interface NucleusGameApi {
  GameName: string;
  GUID: string;
  ExecutableName: string;
  SteamID: string;
  MaxPlayers: number;
  MaxPlayersOneMonitor: number;
  UseNucleusEnvironment: boolean;
  UseGoldberg: boolean;
  SupportsKeyboard: boolean;
  SupportsMultipleKeyboardsAndMice: boolean;
  ResetWindows: boolean;
  UserProfileConfigPath: string;
  UserProfileSavePath: string;
  Hook: NucleusHookConfig;
  ProtoInput: NucleusProtoInputConfig;
  AddOption(name: string, description: string, key: string, values: string[]): void;
  Play: () => void;
}

interface NucleusContextApi {
  PlayerID: number;
  Nickname?: string;
  Width: number;
  Height: number;
  MonitorWidth?: number;
  MonitorHeight?: number;
  NumberOfMonitors?: number;
  EnvironmentPlayer: string;
  RootInstallFolder: string;
  Options?: Record<string, string>;
  StartArguments: string;
  WriteTextFile(filePath: string, lines: string[]): void;
  CopyFolder?(sourceDir: string, targetDir: string): void;
}

interface DotNetSystemIo {
  IO: {
    Directory: {
      Exists(path: string): boolean;
      CreateDirectory(path: string): void;
    };
    File?: {
      Exists(path: string): boolean;
      Delete(path: string): void;
    };
  };
}

declare const Game: NucleusGameApi;
declare const Context: NucleusContextApi;
declare const System: DotNetSystemIo | undefined;
