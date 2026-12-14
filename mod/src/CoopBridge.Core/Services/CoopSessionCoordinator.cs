using System;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Ports;

namespace CoopBridge.Core.Services
{
    public sealed class CoopSessionCoordinator
    {
        public const string DefaultCsmMissingMessage =
            "CSM (Cities: Skylines Multiplayer) mod is not installed or enabled.";

        public const string DefaultHostNotReadyMessage =
            "Player 1 has not started hosting a city yet — load a city on Player 1 and click Join Local Co-Op again";

        private readonly IMultiplayerBridge _bridge;
        private readonly IAudioControl _audio;
        private readonly IHudControl _hud;
        private readonly IStructuredLogger _logger;

        private SessionManifest _manifest;

        public SessionConnectionState State { get; private set; }
        public BridgeErrorCode LastErrorCode { get; private set; }
        public string LastStatusMessage { get; private set; }
        public SessionManifest ActiveManifest { get { return _manifest; } }

        public CoopSessionCoordinator(
            IMultiplayerBridge bridge,
            IAudioControl audio,
            IHudControl hud,
            IStructuredLogger logger)
        {
            if (bridge == null) throw new ArgumentNullException("bridge");
            if (audio == null) throw new ArgumentNullException("audio");
            if (hud == null) throw new ArgumentNullException("hud");
            if (logger == null) throw new ArgumentNullException("logger");

            _bridge = bridge;
            _audio = audio;
            _hud = hud;
            _logger = logger;
            State = SessionConnectionState.Initializing;
            LastErrorCode = BridgeErrorCode.None;
            LastStatusMessage = string.Empty;
        }

        public BridgeActionResult Initialize(SessionManifest manifest)
        {
            if (manifest == null)
            {
                return EnterError(BridgeErrorCode.ManifestMissing, "Session manifest is missing.", "ManifestMissing");
            }

            _manifest = manifest;
            _audio.SetInstanceMuted(manifest.Audio.MuteInstance);
            _hud.ApplyHudScale(HudScaleCalculator.Calculate(manifest.Display));

            string diagnostic;
            if (!_bridge.IsAvailable(out diagnostic))
            {
                string message = string.IsNullOrEmpty(diagnostic) ? DefaultCsmMissingMessage : diagnostic;
                return EnterError(BridgeErrorCode.MultiplayerModMissing, message, "CsmUnavailable");
            }

            if (manifest.Player.Role == PlayerRole.Host)
            {
                Transition(SessionConnectionState.WaitingForCityLoad, "Initialized", "Ready to host when city loads.");
            }
            else
            {
                Transition(SessionConnectionState.ReadyToJoin, "Initialized", "Click Join Local Co-Op once Player 1 loads a city.");
            }

            return BridgeActionResult.Ok(LastStatusMessage);
        }

        public BridgeActionResult OnCityLoaded()
        {
            if (_manifest == null || State == SessionConnectionState.Error)
            {
                return BridgeActionResult.Fail(LastErrorCode, LastStatusMessage);
            }

            if (_manifest.Player.Role != PlayerRole.Host)
            {
                return BridgeActionResult.Ok("Client city loaded.");
            }

            if (State == SessionConnectionState.Hosting && _bridge.IsConnectedOrHosting())
            {
                return BridgeActionResult.Ok("Already hosting local session.");
            }

            BridgeActionResult result = _bridge.StartHost(_manifest.Network.Port, _manifest.Player.Name);
            if (!result.Success)
            {
                return EnterError(result.ErrorCode, result.Message, "HostStartFailed");
            }

            Transition(
                SessionConnectionState.Hosting,
                "HostStarted",
                "Hosting on " + _manifest.Network.HostAddress + ":" + _manifest.Network.Port);
            return result;
        }

        public void OnCityUnloaded()
        {
            if (_manifest == null || _manifest.Player.Role != PlayerRole.Host)
            {
                return;
            }

            if (State == SessionConnectionState.Hosting || _bridge.IsConnectedOrHosting())
            {
                _bridge.Disconnect();
                Transition(SessionConnectionState.Disconnected, "HostStopped", "City unloaded.");
                Transition(SessionConnectionState.WaitingForCityLoad, "HostReady", "Waiting for Player 1 to load a city.");
            }
        }

        public BridgeActionResult RequestJoin()
        {
            if (_manifest == null || State == SessionConnectionState.Error)
            {
                return BridgeActionResult.Fail(LastErrorCode, LastStatusMessage);
            }

            if (_manifest.Player.Role != PlayerRole.Client)
            {
                return BridgeActionResult.Fail(BridgeErrorCode.ConnectionFailed, "Only Player 2 (Client) can invoke Join Local Co-Op.");
            }

            Transition(
                SessionConnectionState.Connecting,
                "JoinClicked",
                "Connecting to " + _manifest.Network.HostAddress + ":" + _manifest.Network.Port);

            BridgeActionResult result = _bridge.JoinHost(
                _manifest.Network.HostAddress,
                _manifest.Network.Port,
                _manifest.Player.Name);

            if (result.Success)
            {
                Transition(SessionConnectionState.Connected, "ClientConnected", "Connected to Player 1's city.");
                return result;
            }

            if (result.ErrorCode == BridgeErrorCode.HostNotReady)
            {
                string notice = string.IsNullOrEmpty(result.Message) ? DefaultHostNotReadyMessage : result.Message;
                LastErrorCode = BridgeErrorCode.HostNotReady;
                Transition(SessionConnectionState.ReadyToJoin, "HostNotReady", notice, BridgeErrorCode.HostNotReady);
                return BridgeActionResult.Fail(BridgeErrorCode.HostNotReady, notice);
            }

            return EnterError(result.ErrorCode, result.Message, "ClientJoinFailed");
        }

        public void OnDisconnected(string reason)
        {
            if (_manifest == null)
            {
                return;
            }

            string detail = string.IsNullOrEmpty(reason) ? "Disconnected from local session." : reason;
            Transition(SessionConnectionState.Disconnected, "Disconnected", detail);

            if (_manifest.Player.Role == PlayerRole.Client)
            {
                Transition(SessionConnectionState.ReadyToJoin, "RejoinReady", "Click Join Local Co-Op to reconnect.");
            }
            else
            {
                Transition(SessionConnectionState.WaitingForCityLoad, "HostReady", "Waiting for Player 1 to load a city.");
            }
        }

        public void Shutdown()
        {
            if (_bridge.IsConnectedOrHosting())
            {
                _bridge.Disconnect();
            }

            if (_manifest != null)
            {
                Transition(SessionConnectionState.Disconnected, "Shutdown", "Co-op bridge shut down.");
            }
            else
            {
                State = SessionConnectionState.Disconnected;
            }
        }

        private BridgeActionResult EnterError(BridgeErrorCode errorCode, string message, string eventName)
        {
            LastErrorCode = errorCode;
            Transition(SessionConnectionState.Error, eventName, message, errorCode);
            return BridgeActionResult.Fail(errorCode, message);
        }

        private void Transition(
            SessionConnectionState nextState,
            string eventName,
            string detail,
            BridgeErrorCode errorCode = BridgeErrorCode.None)
        {
            State = nextState;
            LastStatusMessage = detail ?? string.Empty;

            if (errorCode == BridgeErrorCode.None && nextState != SessionConnectionState.Error)
            {
                LastErrorCode = BridgeErrorCode.None;
            }

            PlayerRole role = _manifest != null ? _manifest.Player.Role : PlayerRole.Host;
            string instanceId = role == PlayerRole.Host ? "P1" : "P2";
            string sessionId = _manifest != null ? _manifest.SessionId : "none";
            int port = _manifest != null ? _manifest.Network.Port : 0;

            _hud.UpdateStatusBadge(role, State, LastStatusMessage);
            _logger.Log(instanceId, role, sessionId, port, State, eventName, errorCode, LastStatusMessage);
        }
    }
}
