using System.Collections.Generic;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Ports;

namespace CoopBridge.Core.Tests.Services
{
    internal sealed class FakeMultiplayerBridge : IMultiplayerBridge
    {
        public bool Available { get; set; } = true;
        public string AvailabilityDiagnostic { get; set; } = string.Empty;
        public BridgeActionResult NextStartHostResult { get; set; } = BridgeActionResult.Ok("Hosting started.");
        public BridgeActionResult NextJoinHostResult { get; set; } = BridgeActionResult.Ok("Connected to host.");
        public BridgeActionResult NextDisconnectResult { get; set; } = BridgeActionResult.Ok("Disconnected.");
        public bool ConnectedOrHosting { get; set; }

        public int StartHostCallCount { get; private set; }
        public int JoinHostCallCount { get; private set; }
        public int DisconnectCallCount { get; private set; }
        public string LastHostAddress { get; private set; }
        public int LastPort { get; private set; }
        public string LastPlayerName { get; private set; }

        public bool IsAvailable(out string diagnosticMessage)
        {
            diagnosticMessage = AvailabilityDiagnostic;
            return Available;
        }

        public BridgeActionResult StartHost(int port, string hostPlayerName)
        {
            StartHostCallCount++;
            LastPort = port;
            LastPlayerName = hostPlayerName;
            if (NextStartHostResult.Success)
            {
                ConnectedOrHosting = true;
            }
            return NextStartHostResult;
        }

        public BridgeActionResult JoinHost(string hostAddress, int port, string clientPlayerName)
        {
            JoinHostCallCount++;
            LastHostAddress = hostAddress;
            LastPort = port;
            LastPlayerName = clientPlayerName;
            if (NextJoinHostResult.Success)
            {
                ConnectedOrHosting = true;
            }
            return NextJoinHostResult;
        }

        public BridgeActionResult Disconnect()
        {
            DisconnectCallCount++;
            ConnectedOrHosting = false;
            return NextDisconnectResult;
        }

        public bool IsConnectedOrHosting()
        {
            return ConnectedOrHosting;
        }
    }

    internal sealed class SpyAudioControl : IAudioControl
    {
        public readonly List<bool> MuteCalls = new List<bool>();
        public void SetInstanceMuted(bool muted) => MuteCalls.Add(muted);
    }

    internal sealed class SpyHudControl : IHudControl
    {
        public readonly List<float> AppliedScales = new List<float>();
        public readonly List<(PlayerRole Role, SessionConnectionState State, string Detail)> BadgeUpdates =
            new List<(PlayerRole, SessionConnectionState, string)>();

        public void ApplyHudScale(float scale) => AppliedScales.Add(scale);

        public void UpdateStatusBadge(PlayerRole role, SessionConnectionState state, string detail)
        {
            BadgeUpdates.Add((role, state, detail));
        }
    }

    internal sealed class SpyStructuredLogger : IStructuredLogger
    {
        public readonly List<(SessionConnectionState State, string EventName, BridgeErrorCode ErrorCode, string Detail)> Entries =
            new List<(SessionConnectionState, string, BridgeErrorCode, string)>();

        public void Log(
            string instanceId,
            PlayerRole role,
            string sessionId,
            int port,
            SessionConnectionState state,
            string eventName,
            BridgeErrorCode errorCode = BridgeErrorCode.None,
            string detail = "")
        {
            Entries.Add((state, eventName, errorCode, detail));
        }
    }

    internal static class ManifestTestFactory
    {
        public static SessionManifest CreateHost(int port = 4230, string name = "Player1")
        {
            return new SessionManifest(
                SessionManifest.SupportedSchemaVersion,
                "coop-test-001",
                new PlayerProfile(0, PlayerRole.Host, name),
                new LocalNetworkEndpoint(SessionManifest.RequiredHostAddress, port),
                new DisplayLayoutConfig(LayoutMode.SplitVertical, 960, 1080, HudScalePreset.Auto),
                new AudioConfig(false),
                new ModProfileConfig(false),
                new InputProfileConfig(false));
        }

        public static SessionManifest CreateClient(int port = 4230, string name = "Player2", bool muteInstance = true)
        {
            return new SessionManifest(
                SessionManifest.SupportedSchemaVersion,
                "coop-test-001",
                new PlayerProfile(1, PlayerRole.Client, name),
                new LocalNetworkEndpoint(SessionManifest.RequiredHostAddress, port),
                new DisplayLayoutConfig(LayoutMode.SplitVertical, 960, 1080, HudScalePreset.Auto),
                new AudioConfig(muteInstance),
                new ModProfileConfig(false),
                new InputProfileConfig(false));
        }
    }
}
