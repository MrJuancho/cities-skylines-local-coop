namespace CoopBridge.Core.Domain
{
    public sealed class PlayerProfile
    {
        public int Slot { get; }
        public PlayerRole Role { get; }
        public string Name { get; }

        public PlayerProfile(int slot, PlayerRole role, string name)
        {
            Slot = slot;
            Role = role;
            Name = name;
        }
    }

    public sealed class LocalNetworkEndpoint
    {
        public string HostAddress { get; }
        public int Port { get; }

        public LocalNetworkEndpoint(string hostAddress, int port)
        {
            HostAddress = hostAddress;
            Port = port;
        }
    }

    public sealed class DisplayLayoutConfig
    {
        public LayoutMode LayoutMode { get; }
        public int WindowWidth { get; }
        public int WindowHeight { get; }
        public HudScalePreset HudScalePreset { get; }

        public DisplayLayoutConfig(
            LayoutMode layoutMode,
            int windowWidth,
            int windowHeight,
            HudScalePreset hudScalePreset)
        {
            LayoutMode = layoutMode;
            WindowWidth = windowWidth;
            WindowHeight = windowHeight;
            HudScalePreset = hudScalePreset;
        }
    }

    public sealed class AudioConfig
    {
        public bool MuteInstance { get; }

        public AudioConfig(bool muteInstance)
        {
            MuteInstance = muteInstance;
        }
    }

    public sealed class ModProfileConfig
    {
        public bool SteamWorkshopEnabled { get; }

        public ModProfileConfig(bool steamWorkshopEnabled)
        {
            SteamWorkshopEnabled = steamWorkshopEnabled;
        }
    }

    public sealed class InputProfileConfig
    {
        public bool ControllerXInputEnabled { get; }

        public InputProfileConfig(bool controllerXInputEnabled)
        {
            ControllerXInputEnabled = controllerXInputEnabled;
        }
    }

    public sealed class SessionManifest
    {
        public const string SupportedSchemaVersion = "1.0.0";
        public const string RequiredHostAddress = "127.0.0.1";
        public const int MinPort = 1024;
        public const int MaxPort = 65535;
        public const int MinWindowWidth = 640;
        public const int MinWindowHeight = 480;
        public const int MaxPlayerNameLength = 32;

        public string SchemaVersion { get; }
        public string SessionId { get; }
        public PlayerProfile Player { get; }
        public LocalNetworkEndpoint Network { get; }
        public DisplayLayoutConfig Display { get; }
        public AudioConfig Audio { get; }
        public ModProfileConfig Mods { get; }
        public InputProfileConfig Input { get; }

        public SessionManifest(
            string schemaVersion,
            string sessionId,
            PlayerProfile player,
            LocalNetworkEndpoint network,
            DisplayLayoutConfig display,
            AudioConfig audio,
            ModProfileConfig mods,
            InputProfileConfig input)
        {
            SchemaVersion = schemaVersion;
            SessionId = sessionId;
            Player = player;
            Network = network;
            Display = display;
            Audio = audio;
            Mods = mods;
            Input = input;
        }
    }
}
